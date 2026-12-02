using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// One entry in the room pool: which prefab, what kind of room, and how often the generator picks it.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Level/Room Definition", fileName = "RoomDefinition")]
    public sealed class RoomDefinition : ScriptableObject
    {
        [SerializeField] private Room _prefab;
        [SerializeField] private RoomType _type = RoomType.Combat;
        [Tooltip("Relative chance of being picked among rooms of the same type. 0 = never picked.")]
        [SerializeField, Min(0f)] private float _weight = 1f;

        public Room Prefab => _prefab;
        public RoomType Type => _type;
        public float Weight => _weight;
    }
}
