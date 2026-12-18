using System;
using Roguelike.Combat.Attachments;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// Hitscan crossbow, the player's main weapon. Base stats come from a WeaponDefinition asset (Weapon_Crossbow).
    ///
    /// The extra things it does for items:
    ///   - Arrows can pierce through several enemies (High caliber arrows).
    ///   - Crit damage can be raised by items (Metal limbs), and Cross eyes ring can double a crit.
    ///   - Raises ArrowHitEnemy once per enemy hit, which is what on-hit items listen to.
    ///   - Counts how many arrows are stuck in each enemy.
    ///
    /// Suggested crossbow numbers (set them in the WeaponDefinition asset, not here):
    ///   Damage 15, Fire Rate 5 (= 300 rounds per minute), Magazine Size 20.
    /// </summary>
    public class CrossbowGun : MonoBehaviour, IWeapon
    {
        // How many colliders one shot can pass through before we stop looking. Enemies with
        // several colliders count once each, so 32 is plenty and keeps the buffer small.
        private const int MaxRaycastHits = 32;

        [Header("Configuration")]
        // Base stats (damage, fire rate, magazine, reload, crit). Uses the same asset type as the rifle.
        [SerializeField] private WeaponDefinition _definition;

        // Usually the player camera. Shots go straight out from this transform. Empty = the camera above this weapon.
        [SerializeField] private Transform _aimOrigin;

        // Colliders on these layers count as weakpoints (for example, heads).
        [SerializeField] private LayerMask _weakpointMask;

        private readonly CrossbowModifiers _modifiers = new CrossbowModifiers();

        // Reused every shot so firing never allocates memory (avoids garbage-collection stutters).
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[MaxRaycastHits];

        private StatBlock _stats;
        private int _currentAmmo;
        private bool _isReloading;
        private float _nextFireTime;
        private float _reloadStartTime;
        private float _reloadCompleteTime;
        private bool _isInitialized;

        public WeaponDefinition Definition => _definition;
        public StatBlock Stats => _stats;
        public CrossbowModifiers Modifiers => _modifiers;
        public Transform AimOrigin => _aimOrigin != null ? _aimOrigin : transform;
        public int CurrentAmmo => _currentAmmo;
        public int MaxAmmo => Mathf.Max(1, Mathf.RoundToInt(_stats.Get(StatType.MagazineSize)));
        public bool IsReloading => _isReloading;

        /// <summary>0 when a reload starts, 1 when done or not reloading. For HUD bars (IWeapon).</summary>
        public float ReloadProgress => _isReloading
            ? Mathf.InverseLerp(_reloadStartTime, _reloadCompleteTime, Time.time)
            : 1f;

        // Raised after every shot, hit or miss.
        public event Action Fired;
        public event Action ReloadStarted;
        public event Action ReloadCompleted;

        // Raised once for every enemy an arrow damages. Items subscribe to this.
        public event Action<ArrowHit> ArrowHitEnemy;

        // Raised when an arrow stops on a wall or floor, for hit effects like bullet-hole dots.
        public event Action<RaycastHit> ArrowHitSurface;

        private void Awake()
        {
            // Empty Aim Origin = the camera this weapon sits under (so the weapon prefab works under any player camera).
            if (_aimOrigin == null)
            {
                Camera parentCamera = GetComponentInParent<Camera>();
                if (parentCamera != null)
                {
                    _aimOrigin = parentCamera.transform;
                }
            }

            if (!_isInitialized && _definition != null)
            {
                Initialize(_definition);
            }
        }

        private void Update()
        {
            // A timestamp instead of a coroutine, same as the rifle.
            if (_isReloading && Time.time >= _reloadCompleteTime)
            {
                _isReloading = false;
                _currentAmmo = MaxAmmo;
                ReloadCompleted?.Invoke();
            }
        }

        public void Initialize(WeaponDefinition definition, StatBlock sharedStatBlock = null)
        {
            _definition = definition;
            _stats = sharedStatBlock ?? CreateStatBlock(definition);
            _currentAmmo = MaxAmmo;
            _isReloading = false;
            _nextFireTime = 0f;
            _isInitialized = true;
        }

        public void TryFire()
        {
            if (!_isInitialized || _isReloading || Time.time < _nextFireTime)
            {
                return;
            }

            if (_currentAmmo <= 0)
            {
                Reload();
                return;
            }

            // Fire rate is read from the stat block every shot, so Golden string applies instantly.
            float fireRate = Mathf.Max(0.01f, _stats.Get(StatType.FireRate));
            _nextFireTime = Time.time + (1f / fireRate);
            _currentAmmo--;

            FireArrow();
            Fired?.Invoke();
        }

        public void Reload()
        {
            if (!_isInitialized || _isReloading || _currentAmmo >= MaxAmmo)
            {
                return;
            }

            _isReloading = true;
            _reloadStartTime = Time.time;
            _reloadCompleteTime = Time.time + Mathf.Max(0.05f, _stats.Get(StatType.ReloadTime));
            ReloadStarted?.Invoke();
        }

        /// <summary>
        /// Rolls Cross eyes ring for damage that doesn't come from the crossbow itself
        /// (lightning, explosions, poison). A Cross eyes crit uses the same crit multiplier as arrows,
        /// so Metal limbs boosts it too.
        /// </summary>
        public float ApplyCrossEyes(float damage)
        {
            if (_modifiers.CrossEyesChance > 0f && UnityEngine.Random.value < _modifiers.CrossEyesChance)
            {
                return damage * CritMultiplier;
            }

            return damage;
        }

        // The crit multiplier every crit uses: the weapon's base (2x) plus Metal limbs' bonus.
        private float CritMultiplier => _definition.CritMultiplier + _modifiers.BonusCritMultiplier;

        private void FireArrow()
        {
            Transform origin = AimOrigin;
            Ray ray = new Ray(origin.position, origin.forward);

            // RaycastNonAlloc returns every collider along the line (needed for piercing),
            // but in no particular order, so we sort them by distance below.
            int count = Physics.RaycastNonAlloc(ray, _hitBuffer, _definition.MaxRange, _definition.HitMask,
                QueryTriggerInteraction.Ignore);
            SortByDistance(_hitBuffer, count);

            int enemiesLeftToHit = 1 + _modifiers.ExtraPierce;
            IDamageable lastTarget = null;
            int pierceIndex = 0;

            for (int i = 0; i < count && enemiesLeftToHit > 0; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();

                if (target == null)
                {
                    // Walls and floors stop the arrow, even if it could still pierce.
                    ArrowHitSurface?.Invoke(hit);
                    return;
                }

                // One enemy can have several colliders on the same line. Only count it once.
                if (ReferenceEquals(target, lastTarget) || target.IsDead)
                {
                    continue;
                }

                lastTarget = target;
                HitEnemy(hit, target, pierceIndex);
                pierceIndex++;
                enemiesLeftToHit--;
            }
        }

        private void HitEnemy(RaycastHit hit, IDamageable target, int pierceIndex)
        {
            bool isWeakpoint = (_weakpointMask.value & (1 << hit.collider.gameObject.layer)) != 0;
            bool isCrit = UnityEngine.Random.value < Mathf.Clamp01(_stats.Get(StatType.CritChance));
            bool isCrossEyesCrit = _modifiers.CrossEyesChance > 0f && UnityEngine.Random.value < _modifiers.CrossEyesChance;

            float damage = _stats.Get(StatType.Damage);

            if (isWeakpoint)
            {
                damage *= _definition.WeakpointMultiplier;
            }

            // Every crit, from the crossbow or Cross eyes, uses the same multiplier (base x2, raised by Metal limbs).
            float critMultiplier = CritMultiplier;

            if (isCrit && isCrossEyesCrit)
            {
                // Both crits on the same arrow ("double crit"): the crit multiplier applies twice, so Metal limbs
                // boosts both layers. Example: 1 Metal limbs = 2.25x, so a double crit is 2.25 x 2.25 = about 5.06x.
                damage *= critMultiplier * critMultiplier;
            }
            else if (isCrit || isCrossEyesCrit)
            {
                damage *= critMultiplier;
            }

            var targetComponent = (Component)target;
            target.TakeDamage(damage, hit.point, hit.normal, this);

            if (isCrit || isCrossEyesCrit)
            {
                // Visuals listen for this (see the EffectVisuals folder).
                CombatEffectEvents.RaiseCrit(targetComponent, hit.point, isCrit && isCrossEyesCrit);
            }

            CombatEffectEvents.RaiseDamageDealt(targetComponent, hit.point, damage, DamageSource.Arrow,
                isCrit || isCrossEyesCrit);

            // Counts arrows stuck in the enemy (the cannon will dislodge them later).
            EnemyAfflictions afflictions = EnemyAfflictions.GetOrAdd(targetComponent);
            afflictions.AddStuckArrow();

            // Items run before the death check, so an arrow that kills can still curse the enemy
            // (a killing blow with Holy cross still makes it explode).
            ArrowHitEnemy?.Invoke(new ArrowHit(target, targetComponent, hit.point, hit.normal,
                damage, isCrit || isCrossEyesCrit, pierceIndex));

            afflictions.CheckForDeath();
        }

        // Insertion sort: fastest choice for the handful of hits one shot produces, and it doesn't allocate.
        private static void SortByDistance(RaycastHit[] hits, int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > current.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }

                hits[j + 1] = current;
            }
        }

        private static StatBlock CreateStatBlock(WeaponDefinition definition)
        {
            var stats = new StatBlock();
            stats.SetBase(StatType.Damage, definition.Damage);
            stats.SetBase(StatType.FireRate, definition.FireRate);
            stats.SetBase(StatType.MagazineSize, definition.MagazineSize);
            stats.SetBase(StatType.ReloadTime, definition.ReloadTime);
            stats.SetBase(StatType.CritChance, definition.CritChance);
            return stats;
        }
    }
}
