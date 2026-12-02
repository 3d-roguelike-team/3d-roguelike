using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// What the room generator builds from: the starting room and the pool of rooms it picks from.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Level/Room Generator Definition", fileName = "RoomGeneratorDefinition")]
    public sealed class RoomGeneratorDefinition : ScriptableObject
    {
        [Tooltip("Room the player starts in. Needs at least one doorway.")]
        [SerializeField] private Room _startRoom;

        [Tooltip("Rooms placed at each exit, picked by weight. Rooms with fewer than 2 doorways are skipped, because they would be dead ends.")]
        [SerializeField] private RoomDefinition[] _rooms = Array.Empty<RoomDefinition>();

        public Room StartRoom => _startRoom;
        public IReadOnlyList<RoomDefinition> Rooms => _rooms;
    }
}
