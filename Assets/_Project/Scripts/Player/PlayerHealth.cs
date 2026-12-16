using System;
using Roguelike.Core;
using Roguelike.Core.Events;
using UnityEngine;

namespace Roguelike.Player
{
    /// <summary>
    /// Makes the player damageable. Max health comes from <see cref="PlayerStats"/>,
    /// and <see cref="PlayerDied"/> is raised on the EventBus when health reaches 0.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        private PlayerStats _playerStats;
        private PlayerMovement _movement;
        private PlayerLook _look;
        private HealthPool _health;

        public float CurrentHealth => _health.Current;
        public float MaxHealth => _health.MaxHealth;
        public bool IsDead => _health.IsDead;

        /// <summary>(current, max). For components on the player, such as hit effects.</summary>
        public event Action<float, float> HealthChanged;

        public event Action Died;

        private void Awake()
        {
            _playerStats = GetComponent<PlayerStats>();
            _movement = GetComponent<PlayerMovement>();
            _look = GetComponent<PlayerLook>();
            _health = new HealthPool(_playerStats.Stats);
        }

        private void OnEnable()
        {
            _playerStats.Stats.Changed += OnStatChanged;
        }

        private void OnDisable()
        {
            _playerStats.Stats.Changed -= OnStatChanged;
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, object source = null)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            bool killed = _health.TakeDamage(amount);
            HealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (killed)
            {
                Die();
            }
        }

        private void OnStatChanged(StatType stat)
        {
            if (stat != StatType.MaxHealth || IsDead)
            {
                return;
            }

            bool killed = _health.OnMaxHealthChanged();
            HealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (killed)
            {
                Die();
            }
        }

        private void Die()
        {
            // A dead player stops moving and looking, so the camera holds still while the death screen is up.
            if (_movement != null)
            {
                _movement.InputEnabled = false;
            }

            if (_look != null)
            {
                _look.InputEnabled = false;
            }

            Died?.Invoke();
            EventBus<PlayerDied>.Raise(new PlayerDied());
        }

        [ContextMenu("Debug/Take 25% Damage")]
        private void DebugTakeQuarterDamage()
        {
            if (Application.isPlaying)
            {
                TakeDamage(MaxHealth * 0.25f, transform.position, Vector3.up, this);
            }
        }

        [ContextMenu("Debug/Kill")]
        private void DebugKill()
        {
            if (Application.isPlaying)
            {
                TakeDamage(CurrentHealth, transform.position, Vector3.up, this);
            }
        }
    }
}
