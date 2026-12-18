using UnityEngine;

namespace Roguelike.Enemies.Fodder
{
    /// <summary>
    /// Tuning for the Fodder (Robot Peasant) drone, DESIGN.md 5.1. It is an <see cref="EnemyDefinition"/>, so
    /// <see cref="EnemyHealth"/> takes it as-is and the base stats (health, damage, speed) stay in one asset.
    /// Attack damage is the enemy's Damage stat times a multiplier, so difficulty scaling on the stat carries over.
    /// </summary>
    [CreateAssetMenu(fileName = "Enemy_Fodder", menuName = "Roguelike/Enemies/Fodder Definition")]
    public class FodderDefinition : EnemyDefinition
    {
        [Header("Detection")]
        [Tooltip("How close the player must be for an awake Fodder to notice them. Once noticed, it keeps hunting.")]
        [SerializeField] private float _aggroRange = 60f;

        [Header("Melee (grab)")]
        [Tooltip("Within this distance (meters, horizontal) the Fodder stops and starts a melee attack.")]
        [SerializeField] private float _meleeRange = 2f;

        [Tooltip("The grab lands only if the player is still within this distance when the wind-up ends.")]
        [SerializeField] private float _meleeReach = 2.75f;

        [Tooltip("Seconds the Fodder stands still (unshielded) before the grab lands.")]
        [SerializeField] private float _meleeWindup = 0.4f;

        [Tooltip("Seconds after a grab before the next one can start.")]
        [SerializeField] private float _meleeCooldown = 1.2f;

        [Tooltip("Melee damage = Damage stat × this.")]
        [SerializeField] private float _meleeDamageMultiplier = 1f;

        [Header("Ranged (FodderProjectile)")]
        [Tooltip("Beyond melee range and within this distance, with line of sight, the Fodder stops to shoot.")]
        [SerializeField] private float _rangedRange = 25f;

        [Tooltip("Seconds the Fodder stands still (unshielded) before the projectile is fired.")]
        [SerializeField] private float _rangedWindup = 0.5f;

        [Tooltip("Seconds after a shot before the next one can start.")]
        [SerializeField] private float _rangedCooldown = 2.5f;

        [Tooltip("Projectile damage = Damage stat × this.")]
        [SerializeField] private float _rangedDamageMultiplier = 1f;

        [SerializeField] private FodderProjectile _projectilePrefab;
        [SerializeField] private float _projectileSpeed = 18f;
        [SerializeField] private float _projectileLifetime = 3f;

        [Tooltip("Radius of the projectile's hit check, in meters.")]
        [SerializeField] private float _projectileRadius = 0.2f;

        [Header("Shield")]
        [Tooltip("Incoming damage is multiplied by this while the Fodder is moving. DESIGN.md 5.1: 0.5.")]
        [Range(0f, 1f)]
        [SerializeField] private float _movingDamageTakenMultiplier = 0.5f;

        public float AggroRange => _aggroRange;
        public float MeleeRange => _meleeRange;
        public float MeleeReach => _meleeReach;
        public float MeleeWindup => _meleeWindup;
        public float MeleeCooldown => _meleeCooldown;
        public float MeleeDamageMultiplier => _meleeDamageMultiplier;
        public float RangedRange => _rangedRange;
        public float RangedWindup => _rangedWindup;
        public float RangedCooldown => _rangedCooldown;
        public float RangedDamageMultiplier => _rangedDamageMultiplier;
        public FodderProjectile ProjectilePrefab => _projectilePrefab;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileLifetime => _projectileLifetime;
        public float ProjectileRadius => _projectileRadius;
        public float MovingDamageTakenMultiplier => _movingDamageTakenMultiplier;

        private void OnValidate()
        {
            _meleeRange = Mathf.Max(0.1f, _meleeRange);
            _meleeReach = Mathf.Max(_meleeRange, _meleeReach);
            _rangedRange = Mathf.Max(_meleeRange, _rangedRange);
            _aggroRange = Mathf.Max(_rangedRange, _aggroRange);
            _meleeWindup = Mathf.Max(0f, _meleeWindup);
            _rangedWindup = Mathf.Max(0f, _rangedWindup);
            _meleeCooldown = Mathf.Max(0f, _meleeCooldown);
            _rangedCooldown = Mathf.Max(0f, _rangedCooldown);
            _projectileSpeed = Mathf.Max(0.1f, _projectileSpeed);
            _projectileLifetime = Mathf.Max(0.1f, _projectileLifetime);
            _projectileRadius = Mathf.Max(0f, _projectileRadius);
        }
    }
}
