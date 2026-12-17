using System;
using System.Collections;
using System.Collections.Generic;
using Roguelike.Core;
using Roguelike.Core.Events;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Builds the level as the player goes (ADR 0003). The start room spawns with a room at every exit.
    /// When the player steps into one of those, the door behind them closes, every other branch is removed
    /// and the new room's exits are filled. Every room spawns with a closed door on each exit, and those open
    /// once the player is inside and the room is cleared. Only forward moves count, so there is no backtracking
    /// and no dead ends.
    /// Rooms follow the stage plan (ADR 0004): combat rooms, a boss room, a shop, repeating. Every placement looks
    /// one room ahead, so a room is only placed where the next room is sure to fit behind it.
    /// Raises the Core events <see cref="RoomPrepared"/>, <see cref="RoomEntered"/>, <see cref="StageStarted"/>,
    /// <see cref="ShopEntered"/> and <see cref="ShopExited"/>, and opens a fight room's exits when Enemies raises <see cref="RoomCleared"/>.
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
        private readonly Dictionary<Room, int> _depths = new Dictionary<Room, int>();
        private readonly Dictionary<Room, DoorwaySocket> _entrances = new Dictionary<Room, DoorwaySocket>();
        private readonly Dictionary<Room, Door> _entranceDoors = new Dictionary<Room, Door>();
        private readonly Dictionary<DoorwaySocket, Door> _exitDoors = new Dictionary<DoorwaySocket, Door>();
        private readonly Dictionary<Room, List<Vector3>> _spawnSpots = new Dictionary<Room, List<Vector3>>();
        private readonly List<RoomDefinition> _candidates = new List<RoomDefinition>();
        private readonly List<RoomDefinition> _lookahead = new List<RoomDefinition>();
        private System.Random _random;
        private System.Random _doorRandom;
        private System.Random _spawnRandom;
        private int _layoutSeed;
        private Room _current;

        private void OnEnable()
        {
            EventBus<RoomCleared>.Subscribe(HandleFightCleared);
        }

        private void OnDisable()
        {
            EventBus<RoomCleared>.Unsubscribe(HandleFightCleared);
        }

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
            _current = Spawn(_definition.StartRoom, pose, null, null, -1, 0);
            SpawnExits(_current);
            _current.MarkCleared();
            EventBus<StageStarted>.Raise(new StageStarted(0));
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

            int depth = _depths[room];
            int combatRooms = _definition.CombatRoomsPerStage;
            RoomType kind = StagePlan.KindAt(depth, combatRooms);

            if (_depths.TryGetValue(previous, out int previousDepth) && StagePlan.KindAt(previousDepth, combatRooms) == RoomType.Shop)
            {
                EventBus<ShopExited>.Raise(new ShopExited());
            }

            if (StagePlan.StartsStage(depth, combatRooms))
            {
                EventBus<StageStarted>.Raise(new StageStarted(StagePlan.StageAt(depth, combatRooms)));
            }

            EventBus<RoomEntered>.Raise(new RoomEntered(depth));

            if (kind == RoomType.Shop)
            {
                // Buying is optional: the exit opens after a few seconds either way.
                EventBus<ShopEntered>.Raise(new ShopEntered());
                StartCoroutine(ClearAfter(room, _definition.ShopExitDelay));
            }
            else if (_definition.ClearFightsWithoutEnemies)
            {
                // Temporary until Enemies raises RoomCleared: nothing to fight, so the room clears on its own.
                StartCoroutine(ClearAfter(room, _definition.PlaceholderClearDelay));
            }
        }

        private void HandleFightCleared(RoomCleared cleared)
        {
            if (_current != null && _depths.TryGetValue(_current, out int depth) && depth == cleared.RoomIndex)
            {
                _current.MarkCleared();
            }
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
            int depth = _depths[parent] + 1;
            AddCandidates(depth, _candidates);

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
                    Bounds bounds = RoomPlacement.ToWorld(prefab.LocalBounds, pose);
                    if (IsBlocked(bounds) || !NextRoomFits(prefab, pose, bounds, index, depth + 1))
                    {
                        continue;
                    }

                    Spawn(prefab, pose, parent, exit, index, depth);
                    return true;
                }
            }

            return false;
        }

        // The rooms that may go at this depth: the combat pool, or the stage's boss or shop room.
        private void AddCandidates(int depth, List<RoomDefinition> into)
        {
            into.Clear();
            switch (StagePlan.KindAt(depth, _definition.CombatRoomsPerStage))
            {
                case RoomType.Boss when IsUsable(_definition.BossRoom):
                    into.Add(_definition.BossRoom);
                    return;
                case RoomType.Shop when IsUsable(_definition.ShopRoom):
                    into.Add(_definition.ShopRoom);
                    return;
            }

            // Combat rooms only, so a boss or shop room added to the pool by mistake can't turn up mid-stage.
            // (If the boss or shop room isn't set, the stage carries on with combat rooms instead.)
            foreach (RoomDefinition definition in _definition.Rooms)
            {
                if (IsUsable(definition) && definition.Type == RoomType.Combat)
                {
                    into.Add(definition);
                }
            }
        }

        private static bool IsUsable(RoomDefinition definition)
        {
            return definition != null && definition.Prefab != null && definition.Weight > 0f && definition.Prefab.Doorways.Count >= 2;
        }

        // Lookahead: would at least one of this room's exits have space for a room of the next depth?
        // Without it, a big room (like the boss arena) could end up with nowhere to go: a dead end.
        private bool NextRoomFits(Room prefab, Pose pose, Bounds bounds, int entranceIndex, int nextDepth)
        {
            AddCandidates(nextDepth, _lookahead);
            for (int e = 0; e < prefab.Doorways.Count; e++)
            {
                DoorwaySocket exit = prefab.Doorways[e];
                if (e == entranceIndex || exit == null)
                {
                    continue;
                }

                Pose exitLocal = RoomPlacement.LocalPose(prefab, exit);
                Vector3 exitPosition = pose.position + pose.rotation * exitLocal.position;
                float exitYaw = RoomPlacement.SnapYaw(pose.rotation.eulerAngles.y + exitLocal.rotation.eulerAngles.y);

                foreach (RoomDefinition next in _lookahead)
                {
                    foreach (DoorwaySocket socket in next.Prefab.Doorways)
                    {
                        if (socket == null || socket.ExitOnly || !Mathf.Approximately(socket.Width, exit.Width) || !Mathf.Approximately(socket.Height, exit.Height))
                        {
                            continue;
                        }

                        Pose nextPose = RoomPlacement.Align(exitPosition, exitYaw, RoomPlacement.LocalPose(next.Prefab, socket));
                        Bounds nextBounds = RoomPlacement.ToWorld(next.Prefab.LocalBounds, nextPose);
                        if (!RoomPlacement.Overlaps(nextBounds, bounds) && !IsBlocked(nextBounds))
                        {
                            return true;
                        }
                    }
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

        private Room Spawn(Room prefab, Pose pose, Room parent, DoorwaySocket parentExit, int entranceIndex, int depth)
        {
            Room room = Instantiate(prefab, pose.position, pose.rotation, transform);
            room.Entered += HandleRoomEntered;
            room.Cleared += HandleRoomCleared;
            _rooms.Add(room);
            _depths[room] = depth;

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
            // They're drawn as gizmos for checking in the editor, and RoomPrepared hands them to Enemies.
            var spots = new List<Vector3>();
            SpawnSpotPicker.Pick(room, _definition, _spawnRandom, spots);
            _spawnSpots[room] = spots;

            // The start room is cleared from the beginning, so it gets no enemies.
            if (parent != null)
            {
                RaiseRoomPrepared(room, depth, spots);
            }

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

        private void RaiseRoomPrepared(Room room, int depth, List<Vector3> spots)
        {
            RoomType type = StagePlan.KindAt(depth, _definition.CombatRoomsPerStage);
            BossSpawnPoint boss = room.BossSpawn;

            EventBus<RoomPrepared>.Raise(new RoomPrepared(
                depth,
                ToRoomKind(type),
                room.transform,
                spots,
                boss != null,
                boss != null ? boss.Position : Vector3.zero,
                _spawnRandom.Next()));
        }

        private static RoomKind ToRoomKind(RoomType type)
        {
            switch (type)
            {
                case RoomType.Boss:
                    return RoomKind.Boss;
                case RoomType.Shop:
                    return RoomKind.Shop;
                default:
                    return RoomKind.Combat;
            }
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
            _depths.Remove(room);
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
