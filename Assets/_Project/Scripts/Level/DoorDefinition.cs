using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>Tuning for doors between rooms.</summary>
    [CreateAssetMenu(menuName = "Roguelike/Level/Door Definition", fileName = "DoorDefinition")]
    public sealed class DoorDefinition : ScriptableObject
    {
        [Tooltip("Seconds a door takes to fully open or close.")]
        [SerializeField, Min(0.01f)] private float _moveDuration = 0.5f;

        public float MoveDuration => _moveDuration;
    }
}
