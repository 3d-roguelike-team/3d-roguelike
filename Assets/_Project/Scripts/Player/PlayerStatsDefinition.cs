using UnityEngine;

namespace Roguelike.Player
{
    /// <summary>
    /// Base values for the player's <see cref="Roguelike.Core.StatBlock"/>.
    /// Attachments change these through stat modifiers, never by editing this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelike/Player/Stats Definition", fileName = "PlayerStatsDefinition")]
    public sealed class PlayerStatsDefinition : ScriptableObject
    {
        [Tooltip("Placeholder until DESIGN.md 3.4 sets a value.")]
        [SerializeField, Min(1f)] private float _maxHealth = 100f;

        public float MaxHealth => _maxHealth;
    }
}
