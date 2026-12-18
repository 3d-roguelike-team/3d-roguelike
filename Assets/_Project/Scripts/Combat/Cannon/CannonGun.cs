using System;
using System.Collections.Generic;
using Roguelike.Combat.Attachments;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// The cannon held under the player's left arm. It's used like an ability or a grenade: its own key,
    /// one round, and the reload is the cooldown. It fires a slow cannonball that travels through the world
    /// (not hitscan) and bursts on whatever it touches. The ball itself does no separate damage: the burst is the
    /// only damage, and every enemy inside it (including the one the ball struck) takes the same amount.
    ///
    /// It's a separate weapon from the crossbow. Both are equipped at once and never share stats:
    /// items only affect the cannon if their Weapon setting is Cannon or Both.
    ///
    /// Base stats come from a WeaponDefinition asset (Weapon_Cannon), the same type as the crossbow's:
    ///   Damage = blast damage to every enemy in it, Magazine Size = 1, Reload Time = the cooldown (5 s),
    ///   Crit Chance = its own crit chance (0 = only Cross eyes can crit it), Max Range = how far the ball flies.
    ///
    /// For animations (not made yet), listen to these events:
    ///   Fired           the key was pressed and a shot is on its way (start the firing animation here)
    ///   BallLaunched    the ball leaves the cannon (after Launch Delay, so a wind-up animation can play first)
    ///   ReloadStarted   the cooldown started
    ///   ReloadCompleted the cannon is ready again
    ///   BallExploded    the ball burst somewhere (for sounds or camera shake)
    /// </summary>
    public class CannonGun : MonoBehaviour, IWeapon
    {
        private const int MaxSplashTargets = 32;

        [Header("Configuration")]
        // Base stats. See the class summary for what each one means for the cannon.
        [SerializeField] private WeaponDefinition _definition;

        // Usually the player camera. The ball flies toward whatever the camera is looking at. Empty = the camera above this weapon.
        [SerializeField] private Transform _aimOrigin;

        // Where the ball appears (the cannon's mouth, under the left arm). Empty = Fallback Muzzle Offset from the camera.
        [SerializeField] private Transform _muzzle;
        [SerializeField] private Vector3 _fallbackMuzzleOffset = new Vector3(-0.35f, -0.3f, 0.6f);

        [Header("Cannonball")]
        // Units per second. Slow enough to see it fly.
        [Min(0.1f)] [SerializeField] private float _ballSpeed = 25f;

        // Downward pull in units per second squared. 0 = flies straight (easiest to aim). Try 5 to 10 for an arc.
        [Min(0f)] [SerializeField] private float _gravity = 0f;

        // The ball's size for hitting things.
        [Min(0.01f)] [SerializeField] private float _ballRadius = 0.2f;

        // Optional model for the ball (no collider needed). Empty = a plain sphere with a short trail.
        [SerializeField] private GameObject _ballVisualPrefab;

        // Seconds between the key press and the ball leaving, so a wind-up animation can play. 0 = instant.
        [Min(0f)] [SerializeField] private float _launchDelay = 0f;

        // Start the cooldown the moment the last round is fired (true), or only when Reload is pressed (false).
        [SerializeField] private bool _reloadRightAfterFiring = true;

        [Header("Splash")]
        // How far the blast reaches from where the ball burst.
        [Min(0f)] [SerializeField] private float _splashRadius = 2.5f;

        // Layers searched for enemies in the blast. Everything except the Player layer (6) by default, so your own
        // blast never hurts you; anything without health is ignored.
        [SerializeField] private LayerMask _splashMask = ~(1 << 6);

        private readonly Collider[] _overlapBuffer = new Collider[MaxSplashTargets];
        private readonly List<IDamageable> _victims = new List<IDamageable>(MaxSplashTargets);

        private StatBlock _stats;
        private int _currentAmmo;
        private bool _isReloading;
        private float _nextFireTime;
        private float _reloadStartTime;
        private float _reloadCompleteTime;
        private bool _launchPending;
        private float _launchTime;
        private bool _isInitialized;

        public WeaponDefinition Definition => _definition;
        public StatBlock Stats => _stats;
        public Transform AimOrigin => _aimOrigin != null ? _aimOrigin : transform;
        public int CurrentAmmo => _currentAmmo;
        public int MaxAmmo => Mathf.Max(1, Mathf.RoundToInt(_stats.Get(StatType.MagazineSize)));
        public bool IsReloading => _isReloading;
        public bool IsReady => _isInitialized && !_isReloading && !_launchPending && _currentAmmo > 0;
        /// <summary>
        /// The blast radius right now: the Inspector's Splash Radius, plus item bonuses, times item multipliers.
        /// Everything that depends on the blast size (like Envy's spread) reads this, so it grows with upgrades.
        /// </summary>

        public float SplashRadius => Mathf.Max(0f, (_splashRadius + BonusSplashRadius) * SplashRadiusMultiplier);

        /// <summary>
        /// Item bonuses for the cannon. Items add to these in their effect's Apply(). The item inventory calls
        /// ResetItemModifiers() every time items change, then lets each item add its part again.
        /// </summary>
        public float BonusSplashRadius { get; set; }
        public float SplashRadiusMultiplier { get; set; } = 1f;

        /// <summary>Multiplies the blast damage (Exploding balls).</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>Chance (0 to 1) to bounce after each blast, rolled again for every bounce (Ricochet balls).</summary>
        public float RicochetChance { get; set; }

        /// <summary>Hard limit on bounces per shot, however high the chance.</summary>
        public int MaxRicochets { get; set; }

        public void ResetItemModifiers()
        {
            BonusSplashRadius = 0f;
            SplashRadiusMultiplier = 1f;
            DamageMultiplier = 1f;
            RicochetChance = 0f;
            MaxRicochets = 0;
        }

        /// <summary>Seconds until the cannon can fire again (0 when ready). For a cooldown icon.</summary>
        public float CooldownRemaining => _isReloading ? Mathf.Max(0f, _reloadCompleteTime - Time.time) : 0f;

        /// <summary>0 right after firing, 1 when ready. For a cooldown icon.</summary>
        public float CooldownProgress => _isReloading
            ? Mathf.InverseLerp(_reloadStartTime, _reloadCompleteTime, Time.time)
            : 1f;

        /// <summary>The cooldown is the cannon's reload, so this is <see cref="CooldownProgress"/> (IWeapon).</summary>
        public float ReloadProgress => CooldownProgress;

        /// <summary>Cross eyes ring's chance. The item inventory keeps this in step with the crossbow's.</summary>
        public float CrossEyesChance { get; set; }

        /// <summary>Metal limbs' bonus, added to the crit multiplier. The item inventory keeps this in step with the crossbow's.</summary>
        public float BonusCritMultiplier { get; set; }

        public event Action Fired;
        public event Action BallLaunched;
        public event Action ReloadStarted;
        public event Action ReloadCompleted;
        public event Action<Vector3> BallExploded;

        // Raised once for every enemy the cannon damages (direct hit and splash). Items subscribe to this.
        public event Action<CannonHit> CannonHitEnemy;

        // Raised when a blast knocks stuck bolts out of an enemy (right after CannonHitEnemy for that enemy).
        public event Action<CannonHit, int> BoltsDislodged;

        // Raised once per blast, after every enemy in it was handled, even if it hit nobody.
        public event Action<Vector3, float> Blasted;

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
            if (_launchPending && Time.time >= _launchTime)
            {
                _launchPending = false;
                LaunchBall();
            }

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
            _launchPending = false;
            _nextFireTime = 0f;
            _isInitialized = true;
        }

        public void TryFire()
        {
            if (!_isInitialized || _isReloading || _launchPending || Time.time < _nextFireTime)
            {
                return;
            }

            if (_currentAmmo <= 0)
            {
                Reload();
                return;
            }

            float fireRate = Mathf.Max(0.01f, _stats.Get(StatType.FireRate));
            _nextFireTime = Time.time + (1f / fireRate);
            _currentAmmo--;
            Fired?.Invoke();

            if (_launchDelay > 0f)
            {
                _launchPending = true;
                _launchTime = Time.time + _launchDelay;
            }
            else
            {
                LaunchBall();
            }

            // The cooldown starts on the key press, so it's always Reload Time from press to ready.
            if (_currentAmmo <= 0 && _reloadRightAfterFiring)
            {
                Reload();
            }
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

        private void LaunchBall()
        {
            Transform aim = AimOrigin;
            Vector3 spawn = _muzzle != null ? _muzzle.position : aim.TransformPoint(_fallbackMuzzleOffset);

            // Fly from the cannon toward whatever is under the crosshair, so the ball lands where you aim
            // even though it starts from the left arm.
            Vector3 target = Physics.Raycast(aim.position, aim.forward, out RaycastHit aimHit, _definition.MaxRange,
                _definition.HitMask, QueryTriggerInteraction.Ignore)
                ? aimHit.point
                : aim.position + aim.forward * _definition.MaxRange;

            Vector3 direction = target - spawn;
            // Something right in front of the face: just fire straight ahead.
            if (direction.sqrMagnitude < 0.01f || Vector3.Dot(direction.normalized, aim.forward) < 0.2f)
            {
                direction = aim.forward;
            }

            // The ball reads the ricochet numbers now, so picking up an item mid-flight doesn't change this shot.
            CannonBall.Launch(this, spawn, direction.normalized * _ballSpeed, _gravity, _ballRadius,
                _definition.MaxRange, _definition.HitMask, transform.root, _ballVisualPrefab,
                RicochetChance, MaxRicochets);
            BallLaunched?.Invoke();
        }

        /// <summary>
        /// Called by the cannonball when it touches something. Every enemy in the blast, including the one the ball
        /// struck, takes the same damage, then the items hear about each one.
        /// </summary>
        internal void Detonate(Collider struck, Vector3 point)
        {
            IDamageable direct = struck != null ? struck.GetComponentInParent<IDamageable>() : null;
            if (direct != null && direct.IsDead)
            {
                direct = null;
            }

            // Collect everyone first: damaging one enemy can set off explosions (Wrath) that kill others.
            _victims.Clear();
            if (direct != null)
            {
                _victims.Add(direct);
            }

            float radius = SplashRadius;
            int count = Physics.OverlapSphereNonAlloc(point, radius, _overlapBuffer, _splashMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlapBuffer[i].GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead && !_victims.Contains(target))
                {
                    _victims.Add(target);
                }
            }

            CombatEffectEvents.RaiseCannonExploded(point, radius);
            BallExploded?.Invoke(point);

            // Copy, in case an item reacting to a hit somehow fires another cannonball.
            IDamageable[] victims = _victims.ToArray();
            for (int i = 0; i < victims.Length; i++)
            {
                IDamageable target = victims[i];
                // Skip anything that's gone, including enemies an earlier Wrath explosion just killed.
                if ((target as UnityEngine.Object) == null || target.IsDead)
                {
                    continue;
                }

                bool isDirect = ReferenceEquals(target, direct);
                HitEnemy(target, point, isDirect);
            }

            Blasted?.Invoke(point, radius);
        }

        private void HitEnemy(IDamageable target, Vector3 blastCenter, bool isDirect)
        {
            var targetComponent = (Component)target;

            // One damage value for the whole blast. No direct-hit bonus, no weakpoints.
            float damage = _stats.Get(StatType.Damage) * DamageMultiplier;

            // Same crit rules as the crossbow: its own crit and Cross eyes can each crit, and both together
            // apply the crit multiplier twice. Metal limbs raises the multiplier for every crit, cannon included.
            bool isCrit = UnityEngine.Random.value < Mathf.Clamp01(_stats.Get(StatType.CritChance));
            bool isCrossEyesCrit = CrossEyesChance > 0f && UnityEngine.Random.value < CrossEyesChance;
            float critMultiplier = _definition.CritMultiplier + BonusCritMultiplier;
            if (isCrit && isCrossEyesCrit)
            {
                damage *= critMultiplier * critMultiplier;
            }
            else if (isCrit || isCrossEyesCrit)
            {
                damage *= critMultiplier;
            }

            bool anyCrit = isCrit || isCrossEyesCrit;
            Vector3 enemyPosition = targetComponent.transform.position;
            Vector3 hitPoint = isDirect ? blastCenter : enemyPosition;
            Vector3 away = enemyPosition - blastCenter;
            Vector3 normal = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;

            target.TakeDamage(damage, hitPoint, normal, this);

            if (anyCrit)
            {
                CombatEffectEvents.RaiseCrit(targetComponent, hitPoint, isCrit && isCrossEyesCrit);
            }

            CombatEffectEvents.RaiseDamageDealt(targetComponent, hitPoint, damage, DamageSource.Cannon, anyCrit);

            // Cannon hits are NOT bolts: nothing is added to the enemy's stuck-arrow count here.
            int stuckBolts = targetComponent.TryGetComponent(out EnemyAfflictions afflictions) ? afflictions.StuckArrows : 0;

            // Items run before the death check, same as arrows, so a killing blow still triggers sins early
            // (a cursed enemy explodes from the cannon hit, not a second time on death).
            var hit = new CannonHit(target, targetComponent, blastCenter, damage, anyCrit, isDirect, stuckBolts);
            CannonHitEnemy?.Invoke(hit);

            // Dislodge (built in): the blast knocks every stuck bolt out of every enemy it touches.
            // Done AFTER the items above, so anything that scales with stuck bolts still sees them.
            if (afflictions == null)
            {
                targetComponent.TryGetComponent(out afflictions);
            }

            if (afflictions != null && afflictions.StuckArrows > 0)
            {
                int knockedOut = afflictions.DislodgeAllArrows();
                CombatEffectEvents.RaiseBoltsDislodged(targetComponent, knockedOut);
                BoltsDislodged?.Invoke(hit, knockedOut);
            }

            if (afflictions != null || targetComponent.TryGetComponent(out afflictions))
            {
                afflictions.CheckForDeath();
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
