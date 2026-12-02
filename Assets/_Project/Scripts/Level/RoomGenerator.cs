using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Builds the level as the player goes (ADR 0003). The start room spawns with a room at every exit.
    /// When the player steps into one of those, the door behind them closes, every other branch is removed
    /// and the new room's exits are filled. Every room spawns with a closed door on each exit, and those open
    /// once the player is inside and the room is cleared. Only forward moves count, so there is no backtracking
    /// and no dead ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomGenerator : MonoBehaviour
    {
        [SerializeField] private RoomGeneratorDefinition _definition;

        [Tooltip("Layers that count as the player walking into a room.")]
        [SerializeField] private LayerMask _playerMask;

        [Tooltip("Start building as soon as the scene starts. Turn off once something else (the run) calls Begin.")]
        [SerializeField] private bool _beginOnStart = true;

        [Tooltip("Seed used when beginning on start. 0 picks a random one. The seed is logged so a layout can be replayed.")]
        [SerializeField] private int _seed;

        private readonly List<Room> _rooms = new List<Room>();
        private readonly Dictionary<Room, Room> _parents = new Dictionary<Room, Room>();
        private readonly Dictionary<Room, DoorwaySocket> _entrances = new Dictionary<Room, DoorwaySocket>();
        private readonly Dictionary<Room, Door> _entranceDoors = new Dictionary<Room, Door>();
        private readonly Dictionary<DoorwaySocket, Door> _exitDoors = new Dictionary<DoorwaySocket, Door>();
        private readonly List<RoomDefinition> _candidates = new List<RoomDefinition>();
        private System.Random _random;
        private System.Random _doorRandom;
        private System.Random _spawnRandom;
        private readonly Dictionary<Room, List<Vector3>> _spawnSpots = new Dictionary<Room, List<Vector3>>();
        private int _layoutSeed;
        private Room _current;

        private void Start()
        {
            if (_beginOnStart)
            {
                Begin(_seed != 0 ? _seed : Environment.TickCount);
            }
        }

        /// <summary>Clears any existing layout and builds a new one from <paramref name="seed"/> at this transform.</summary>
        public void Begin(int seed)
        {
            Clear();

            if (_definition == null || _definition.StartRoom == null)
            {
                Debug.LogError("RoomGenerator needs a definition with a start room.", this);
                return;
            }

            _layoutSeed = seed;
            _random = new System.Random(seed);

            // Separate streams, so door and spawn picks never change the room layout for a given seed.
            _doorRandom = new System.Random(unchecked(seed * 31 + 7));
            _spawnRandom = new System.Random(unchecked(seed * 37 + 11));
            Debug.Log($"RoomGenerator seed: {seed}", this);

            var pose = new Pose(transform.position, Quaternion.Euler(0f, RoomPlacement.SnapYaw(transform.eulerAngles.y), 0f));
            _current = Spawn(_definition.StartRoom, pose, null, null, -1);
            SpawnExits(_current);
            _current.MarkCleared();
        }

        /// <summary>Removes every room this generator spawned.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            for (int i = _rooms.Count - 1; i >= 0; i--)
            {
                Despawn(_rooms[i]);
            }

            _current = null;
        }

        private void HandleRoomEntered(Room room, Collider other)
        {
            if ((_playerMask.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            // Only a step forward counts: walking back, or into a room that's already current, does nothing.
            if (!_parents.TryGetValue(room, out Room parent) || parent != _current)
            {
                return;
            }

            Room previous = _current;
            _current = room;

            // Lock the way back. The room's trigger sits inside its walls, so the player is clear of the doorway.
            // The door belongs to the room behind, so hand it to this room before that one is removed.
            if (_entranceDoors.TryGetValue(room, out Door entranceDoor))
            {
                entranceDoor.Close();
                entranceDoor.transform.SetParent(room.transform, true);
            }

            // Keep the room behind until the next step, so it doesn't vanish while its door is still closing.
            // Everything older, and every branch not taken, goes.
            for (int i = _rooms.Count - 1; i >= 0; i--)
            {
                Room existing = _rooms[i];
                if (existing != room && existing != previous)
                {
                    Despawn(existing);
                }
            }

            SpawnExits(room);

            // Placeholder until enemies exist: nothing to fight, so the room clears on a timer.
            StartCoroutine(ClearAfter(room, _definition.PlaceholderClearDelay));
        }

        private IEnumerator ClearAfter(Room room, float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            if (room != null)
            {
                room.MarkCleared();
            }
        }

        private void HandleRoomCleared(Room room)
        {
            foreach (Room child in _rooms)
            {
                if (_parents.TryGetValue(child, out Room parent) && parent == room && _entranceDoors.TryGetValue(child, out Door door))
                {
                    door.Open();
                }
            }
        }

        private void SpawnExits(Room room)
        {
            _entrances.TryGetValue(room, out DoorwaySocket entrance);
            int exits = 0;
            int filled = 0;

            foreach (DoorwaySocket exit in room.Doorways)
            {
                if (exit == null || exit == entrance)
                {
                    continue;
                }

                exits++;
                if (TryFill(room, exit))
                {
                    filled++;
                }
                else
                {
                    // Its door was placed closed when the room spawned and never opens.
                    Debug.LogWarning($"No room fits {room.name}/{exit.name}, so it stays sealed.", exit);
                }
            }

            if (exits > 0 && filled == 0)
            {
                Debug.LogError($"Dead end: no room fits any exit of {room.name} (seed {_layoutSeed}).", room);
            }
        }

        private bool TryFill(Room parent, DoorwaySocket exit)
        {
            _candidates.Clear();
            foreach (RoomDefinition definition in _definition.Rooms)
            {
                if (definition != null && definition.Prefab != null && definition.Weight > 0f && definition.Prefab.Doorways.Count >= 2)
                {
                    _candidates.Add(definition);
                }
            }

            float exitYaw = exit.transform.eulerAngles.y;
            while (_candidates.Count > 0)
            {
                Room prefab = TakeWeighted(_candidates).Prefab;
                int count = prefab.Doorways.Count;
                int first = _random.Next(count);

                for (int i = 0; i < count; i++)
                {
                    int index = (first + i) % count;
                    DoorwaySocket socket = prefab.Doorways[index];
                    if (socket == null || socket.ExitOnly || !Mathf.Approximately(socket.Width, exit.Width) || !Mathf.Approximately(socket.Height, exit.Height))
                    {
                        continue;
                    }

                    Pose pose = RoomPlacement.Align(exit.Position, exitYaw, RoomPlacement.LocalPose(prefab, socket));
                    if (IsBlocked(RoomPlacement.ToWorld(prefab.LocalBounds, pose)))
                    {
                        continue;
                    }

                    Spawn(prefab, pose, parent, exit, index);
                    return true;
                }
            }

            return false;
        }

        private bool IsBlocked(Bounds bounds)
        {
            foreach (Room room in _rooms)
            {
                var pose = new Pose(room.transform.position, room.transform.rotation);
                if (RoomPlacement.Overlaps(bounds, RoomPlacement.ToWorld(room.LocalBounds, pose)))
                {
                    return true;
                }
            }

            return false;
        }

        private RoomDefinition TakeWeighted(List<RoomDefinition> pool)
        {
            float total = 0f;
            foreach (RoomDefinition definition in pool)
            {
                total += definition.Weight;
            }

            double roll = _random.NextDouble() * total;
            int picked = pool.Count - 1;
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= pool[i].Weight;
                if (roll < 0d)
                {
                    picked = i;
                    break;
                }
            }

            RoomDefinition result = pool[picked];
            pool.RemoveAt(picked);
            return result;
        }

        private Room Spawn(Room prefab, Pose pose, Room parent, DoorwaySocket parentExit, int entranceIndex)
        {
            Room room = Instantiate(prefab, pose.position, pose.rotation, transform);
            room.Entered += HandleRoomEntered;
            room.Cleared += HandleRoomCleared;
            _rooms.Add(room);

            DoorwaySocket entrance = parent != null ? room.Doorways[entranceIndex] : null;
            if (parent != null)
            {
                _parents[room] = parent;
                _entrances[room] = entrance;

                // The way in already has a door: the parent's exit door. It opens when the parent is cleared.
                if (_exitDoors.TryGetValue(parentExit, out Door door))
                {
                    _entranceDoors[room] = door;
                    if (parent.IsCleared)
                    {
                        door.Open();
                    }
                }
            }

            // Enemy spots are picked as the room appears, one room ahead of the player, at new places every run.
            // Until enemies hook in (ADR 0004, #83) they're only drawn as gizmos.
            var spots = new List<Vector3>();
            SpawnSpotPicker.Pick(room, _definition, _spawnRandom, spots);
            _spawnSpots[room] = spots;

            // Every exit starts behind a closed door, so rooms ahead never show a gap into nothing.
            foreach (DoorwaySocket exit in room.Doorways)
            {
                if (exit != null && exit != entrance)
                {
                    SpawnClosedDoor(room, exit);
                }
            }

            return room;
        }

        private void SpawnClosedDoor(Room owner, DoorwaySocket socket)
        {
            IReadOnlyList<Door> doors = _definition.Doors;
            if (doors.Count == 0)
            {
                return;
            }

            Door prefab = doors[_doorRandom.Next(doors.Count)];
            if (prefab == null)
            {
                return;
            }

            // Prefabs are saved closed, so a new door needs no setup.
            _exitDoors[socket] = Instantiate(prefab, socket.Position, socket.transform.rotation, owner.transform);
        }

        private void Despawn(Room room)
        {
            _rooms.Remove(room);
            _parents.Remove(room);
            _entrances.Remove(room);
            _entranceDoors.Remove(room);
            _spawnSpots.Remove(room);

            if (room != null)
            {
                foreach (DoorwaySocket socket in room.Doorways)
                {
                    _exitDoors.Remove(socket);
                }

                room.Entered -= HandleRoomEntered;
                room.Cleared -= HandleRoomCleared;
                Destroy(room.gameObject);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.2f, 0.2f);
            foreach (List<Vector3> spots in _spawnSpots.Values)
            {
                foreach (Vector3 spot in spots)
                {
                    Gizmos.DrawWireSphere(spot + Vector3.up, 1f);
                }
            }
        }
    }
}
