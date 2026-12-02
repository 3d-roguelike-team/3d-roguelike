using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Builds the level as the player goes (ADR 0003). The start room spawns with a room at every exit.
    /// When the player steps into one of those, every other branch is removed and the new room's exits
    /// are filled. Only forward moves count, so there is no backtracking and no dead ends.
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
        private readonly List<RoomDefinition> _candidates = new List<RoomDefinition>();
        private System.Random _random;
        private Room _current;

        /// <summary>The room the player is in.</summary>
        public Room CurrentRoom => _current;

        /// <summary>Seed of the current layout.</summary>
        public int Seed { get; private set; }

        /// <summary>Raised when the player moves forward into a new room, after its exits are filled.</summary>
        public event Action<Room> RoomEntered;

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

            Seed = seed;
            _random = new System.Random(seed);
            Debug.Log($"RoomGenerator seed: {seed}", this);

            var pose = new Pose(transform.position, Quaternion.Euler(0f, RoomPlacement.SnapYaw(transform.eulerAngles.y), 0f));
            _current = Spawn(_definition.StartRoom, pose, null, -1);
            SpawnExits(_current);
        }

        /// <summary>Removes every room this generator spawned.</summary>
        public void Clear()
        {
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

            // Keep the room behind for now so the floor doesn't vanish while the player is still in the doorway.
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
            RoomEntered?.Invoke(room);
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
                    Debug.LogWarning($"No room fits {room.name}/{exit.name}. It stays open until doors can seal it.", exit);
                }
            }

            if (exits > 0 && filled == 0)
            {
                Debug.LogError($"Dead end: no room fits any exit of {room.name} (seed {Seed}).", room);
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
                    if (socket == null || !Mathf.Approximately(socket.Width, exit.Width) || !Mathf.Approximately(socket.Height, exit.Height))
                    {
                        continue;
                    }

                    Pose pose = RoomPlacement.Align(exit.Position, exitYaw, RoomPlacement.LocalPose(prefab, socket));
                    if (IsBlocked(RoomPlacement.ToWorld(prefab.LocalBounds, pose)))
                    {
                        continue;
                    }

                    Spawn(prefab, pose, parent, index);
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

        private Room Spawn(Room prefab, Pose pose, Room parent, int entranceIndex)
        {
            Room room = Instantiate(prefab, pose.position, pose.rotation, transform);
            room.Entered += HandleRoomEntered;
            _rooms.Add(room);

            if (parent != null)
            {
                _parents[room] = parent;
                _entrances[room] = room.Doorways[entranceIndex];
            }

            return room;
        }

        private void Despawn(Room room)
        {
            _rooms.Remove(room);
            _parents.Remove(room);
            _entrances.Remove(room);

            if (room != null)
            {
                room.Entered -= HandleRoomEntered;
                Destroy(room.gameObject);
            }
        }
    }
}
