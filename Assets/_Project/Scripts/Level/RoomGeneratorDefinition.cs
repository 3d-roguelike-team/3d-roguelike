using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// What the room generator builds from: the starting room, the pool of rooms it picks from, and the doors it puts in doorways.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Level/Room Generator Definition", fileName = "RoomGeneratorDefinition")]
    public sealed class RoomGeneratorDefinition : ScriptableObject
    {
        [Tooltip("Room the player starts in. Needs at least one doorway.")]
        [SerializeField] private Room _startRoom;

        [Tooltip("Rooms placed at each exit, picked by weight. Rooms with fewer than 2 doorways are skipped, because they would be dead ends.")]
        [SerializeField] private RoomDefinition[] _rooms = Array.Empty<RoomDefinition>();

        [Tooltip("Doors placed in doorways, one picked at random for each doorway (equal chance). Leave empty for open doorways.")]
        [SerializeField] private Door[] _doors = Array.Empty<Door>();

        [Tooltip("Temporary, until enemies exist: a room counts as cleared this many seconds after you enter it, which opens its exits. 0 opens them as the door behind closes.")]
        [SerializeField, Min(0f)] private float _placeholderClearDelay;

        [Header("Enemy spawn spots")]
        [Tooltip("Most spawn spots picked per room. How many get used is up to whatever spawns the enemies.")]
        [SerializeField, Min(0)] private int _maxSpawnsPerRoom = 16;

        [Tooltip("Spawn spots stay at least this far apart, in meters.")]
        [SerializeField, Min(0f)] private float _spawnSpacing = 7f;

        [Tooltip("Spawn spots stay at least this far from any doorway, so nothing appears right next to the player walking in.")]
        [SerializeField, Min(0f)] private float _spawnDoorClearance = 14f;

        [Tooltip("Spawn spots stay at least this far from walls, cover and platform edges.")]
        [SerializeField, Min(0f)] private float _spawnEdgeClearance = 2f;

        public Room StartRoom => _startRoom;
        public IReadOnlyList<RoomDefinition> Rooms => _rooms;
        public IReadOnlyList<Door> Doors => _doors;
        public float PlaceholderClearDelay => _placeholderClearDelay;
        public int MaxSpawnsPerRoom => _maxSpawnsPerRoom;
        public float SpawnSpacing => _spawnSpacing;
        public float SpawnDoorClearance => _spawnDoorClearance;
        public float SpawnEdgeClearance => _spawnEdgeClearance;
    }
}
