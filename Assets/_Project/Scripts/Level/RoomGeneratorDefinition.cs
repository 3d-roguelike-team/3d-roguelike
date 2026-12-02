using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// What the room generator builds from: the start room, the combat room pool, the boss and shop rooms that end
    /// each stage (ADR 0004), and the doors it puts in doorways.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Level/Room Generator Definition", fileName = "RoomGeneratorDefinition")]
    public sealed class RoomGeneratorDefinition : ScriptableObject
    {
        [Tooltip("Room the player starts in. Needs at least one doorway.")]
        [SerializeField] private Room _startRoom;

        [Tooltip("Combat rooms placed at each exit, picked by weight. Rooms with fewer than 2 doorways are skipped, because they would be dead ends.")]
        [SerializeField] private RoomDefinition[] _rooms = Array.Empty<RoomDefinition>();

        [Header("Stage")]
        [Tooltip("Combat rooms in each stage before the boss room. Each stage is this many combat rooms, a boss room, then a shop.")]
        [SerializeField, Min(1)] private int _combatRoomsPerStage = 4;

        [Tooltip("The room after the last combat room of every stage.")]
        [SerializeField] private RoomDefinition _bossRoom;

        [Tooltip("The room after every boss room.")]
        [SerializeField] private RoomDefinition _shopRoom;

        [Tooltip("Seconds after entering the shop before its exit opens, whether or not anything was bought.")]
        [SerializeField, Min(0f)] private float _shopExitDelay = 3f;

        [Tooltip("Doors placed in doorways, one picked at random for each doorway (equal chance). Leave empty for open doorways.")]
        [SerializeField] private Door[] _doors = Array.Empty<Door>();

        [Tooltip("Temporary, until enemies exist: combat and boss rooms count as cleared on their own after Placeholder Clear Delay. Turn off once Enemies raises RoomCleared.")]
        [SerializeField] private bool _clearFightsWithoutEnemies = true;

        [Tooltip("Temporary: with the switch above on, seconds after entering before a fight room counts as cleared. 0 opens the exits as the door behind closes.")]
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
        public int CombatRoomsPerStage => _combatRoomsPerStage;
        public RoomDefinition BossRoom => _bossRoom;
        public RoomDefinition ShopRoom => _shopRoom;
        public float ShopExitDelay => _shopExitDelay;
        public bool ClearFightsWithoutEnemies => _clearFightsWithoutEnemies;
        public IReadOnlyList<Door> Doors => _doors;
        public float PlaceholderClearDelay => _placeholderClearDelay;
        public int MaxSpawnsPerRoom => _maxSpawnsPerRoom;
        public float SpawnSpacing => _spawnSpacing;
        public float SpawnDoorClearance => _spawnDoorClearance;
        public float SpawnEdgeClearance => _spawnEdgeClearance;
    }
}
