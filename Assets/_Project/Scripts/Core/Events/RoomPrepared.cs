using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Core.Events
{
    /// <summary>
    /// Raised by Level when a room is placed one step ahead of the player (ADR 0004). Enemies spawns the room's
    /// group here, asleep, and wakes it on the <see cref="RoomEntered"/> with the same <see cref="RoomIndex"/>.
    /// </summary>
    public readonly struct RoomPrepared
    {
        /// <summary>
        /// The same index <see cref="RoomEntered"/> and <see cref="RoomCleared"/> use (the room's depth). Rooms on
        /// different branches can share it; only the one the player walks into survives, the rest are destroyed.
        /// </summary>
        public readonly int RoomIndex;

        public readonly RoomKind Kind;

        /// <summary>The room's root. Spawn enemies under it, so they're removed along with the room.</summary>
        public readonly Transform Room;

        /// <summary>Spots on the room's NavMesh, in world space, already spaced apart and clear of doorways.</summary>
        public readonly IReadOnlyList<Vector3> SpawnPoints;

        public readonly bool HasBossSpawn;

        /// <summary>Where the boss stands, in world space. Only meaningful when <see cref="HasBossSpawn"/> is true.</summary>
        public readonly Vector3 BossSpawn;

        /// <summary>Seed for any random choices about this room's enemies, so a run seed replays the same groups.</summary>
        public readonly int Seed;

        public RoomPrepared(
            int roomIndex,
            RoomKind kind,
            Transform room,
            IReadOnlyList<Vector3> spawnPoints,
            bool hasBossSpawn,
            Vector3 bossSpawn,
            int seed)
        {
            RoomIndex = roomIndex;
            Kind = kind;
            Room = room;
            SpawnPoints = spawnPoints;
            HasBossSpawn = hasBossSpawn;
            BossSpawn = bossSpawn;
            Seed = seed;
        }
    }
}
