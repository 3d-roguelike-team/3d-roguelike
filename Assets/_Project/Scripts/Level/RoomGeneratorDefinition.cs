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

        public Room StartRoom => _startRoom;
        public IReadOnlyList<RoomDefinition> Rooms => _rooms;
        public IReadOnlyList<Door> Doors => _doors;
        public float PlaceholderClearDelay => _placeholderClearDelay;
    }
}
