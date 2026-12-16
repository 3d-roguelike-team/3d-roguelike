using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Player
{
    /// <summary>
    /// Owns the player's single <see cref="StatBlock"/> (ARCHITECTURE.md: the player owns one StatBlock).
    /// Other player components read stats from here so attachment modifiers reach all of them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStats : MonoBehaviour
    {
        [SerializeField] private PlayerStatsDefinition _definition;

        private StatBlock _stats;

        public StatBlock Stats
        {
            get
            {
                // Built on first use so components can read it in their own Awake, in any order.
                if (_stats == null)
                {
                    _stats = new StatBlock();
                    if (_definition != null)
                    {
                        _stats.SetBase(StatType.MaxHealth, _definition.MaxHealth);
                    }
                    else
                    {
                        Debug.LogError($"{nameof(PlayerStats)} on {name} has no {nameof(PlayerStatsDefinition)} assigned.", this);
                    }
                }

                return _stats;
            }
        }
    }
}
