using System;
using Roguelike.Core;

namespace Roguelike.Player
{
    /// <summary>
    /// Pure health logic for the player, kept out of the MonoBehaviour so it can be unit tested.
    /// Max health is always read from the <see cref="StatBlock"/>, so attachments can change it.
    /// </summary>
    public sealed class HealthPool
    {
        private readonly StatBlock _stats;
        private float _lastMax;

        public HealthPool(StatBlock stats)
        {
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
            _lastMax = MaxHealth;
            Current = _lastMax;
        }

        public float Current { get; private set; }
        public float MaxHealth => _stats.Get(StatType.MaxHealth);
        public bool IsDead => Current <= 0f;

        /// <summary>
        /// Removes health. Returns true only on the hit that kills.
        /// </summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return false;
            }

            Current = Math.Max(0f, Current - amount);
            return IsDead;
        }

        /// <summary>
        /// Call when MaxHealth changes. Gaining max health also heals by the amount gained;
        /// losing it only clamps current health. Returns true if the change killed the player.
        /// </summary>
        public bool OnMaxHealthChanged()
        {
            if (IsDead)
            {
                return false;
            }

            float max = MaxHealth;
            float gained = max - _lastMax;
            _lastMax = max;

            if (gained > 0f)
            {
                Current += gained;
            }

            Current = Math.Min(Current, Math.Max(0f, max));
            return IsDead;
        }
    }
}
