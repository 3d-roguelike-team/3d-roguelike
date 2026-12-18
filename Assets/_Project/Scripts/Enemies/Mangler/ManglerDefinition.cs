using Roguelike.Enemies.Fodder;
using UnityEngine;

namespace Roguelike.Enemies.Mangler
{
    /// <summary>
    /// Tuning for the Mangler boss (DESIGN.md 5.2). It is an <see cref="EnemyDefinition"/>, so <see cref="EnemyHealth"/>
    /// takes it as-is; set its Tier to Boss. Orb damage is the enemy's Damage stat times a multiplier, so difficulty
    /// scaling carries over. Orbs reuse the <see cref="FodderProjectile"/> component on their own prefab.
    /// </summary>
    [CreateAssetMenu(fileName = "Enemy_Mangler", menuName = "Roguelike/Enemies/Mangler Definition")]
    public class ManglerDefinition : EnemyDefinition
    {
        [Header("Detection")]
        [Tooltip("How close the player must be for an awake Mangler to notice them. The boss arena is 160 m across.")]
        [SerializeField] private float _aggroRange = 120f;

        [Header("Positioning")]
        [Tooltip("The Mangler walks to spots this far from the player (meters, horizontal): not too close, not fleeing.")]
        [SerializeField] private float _preferredMinDistance = 15f;

        [SerializeField] private float _preferredMaxDistance = 30f;

        [Tooltip("Each new spot is up to this many degrees around the player from where the Mangler is now, so it circles.")]
        [SerializeField, Range(0f, 180f)] private float _repositionAngle = 60f;

        [Tooltip("Seconds before it picks a new spot, even if it hasn't reached the last one.")]
        [SerializeField] private float _repositionInterval = 3f;

        [Header("Attacks (shared)")]
        [Tooltip("Seconds after waking before the first attack, so the player has a moment to get their bearings.")]
        [SerializeField] private float _firstAttackDelay = 1.5f;

        [Tooltip("Seconds between the end of one attack and the start of the next.")]
        [SerializeField] private float _attackCooldown = 2.5f;

        [SerializeField] private FodderProjectile _orbPrefab;

        [Tooltip("Slower than Fodder shots on purpose: orbs are meant to be dodged.")]
        [SerializeField] private float _orbSpeed = 12f;

        [SerializeField] private float _orbLifetime = 8f;

        [Tooltip("Radius of each orb's hit check, in meters.")]
        [SerializeField] private float _orbRadius = 0.5f;

        [Header("Volley (aimed fan)")]
        [Tooltip("Within this distance, with line of sight, the Mangler stops to fire a volley.")]
        [SerializeField] private float _volleyRange = 45f;

        [Tooltip("Seconds it stands still (unshielded) before the volley fires. The Shooting Orb animation is 0.6 s.")]
        [SerializeField] private float _volleyWindup = 0.6f;

        [SerializeField, Min(1)] private int _volleyOrbs = 3;

        [Tooltip("Degrees between the outermost orbs of a volley.")]
        [SerializeField, Range(0f, 180f)] private float _volleySpread = 30f;

        [Tooltip("Each volley orb's damage = Damage stat × this.")]
        [SerializeField] private float _volleyDamageMultiplier = 1f;

        [Header("Phase 2")]
        [Tooltip("Phase 2 starts when health falls to this fraction of max (0.5 = half). It doesn't go back.")]
        [SerializeField, Range(0f, 1f)] private float _phaseTwoHealthFraction = 0.5f;

        [SerializeField, Min(1)] private int _phaseTwoVolleyOrbs = 5;

        [Tooltip("Attack Cooldown is multiplied by this in phase 2 (0.7 = 30% shorter).")]
        [SerializeField, Range(0.1f, 1f)] private float _phaseTwoCooldownMultiplier = 0.7f;

        [Tooltip("Move speed is multiplied by this in phase 2.")]
        [SerializeField, Min(0.1f)] private float _phaseTwoSpeedMultiplier = 1.3f;

        [Header("Ring (phase 2 only)")]
        [Tooltip("Chance (0 to 1) that a phase 2 attack is a ring instead of a volley. Without line of sight it's always a ring.")]
        [SerializeField, Range(0f, 1f)] private float _ringChance = 0.35f;

        [Tooltip("Longer than the volley wind-up, so the player sees it coming.")]
        [SerializeField] private float _ringWindup = 1f;

        [SerializeField, Min(3)] private int _ringOrbs = 16;

        [Tooltip("Height above the Mangler's feet the ring flies at. Low enough to jump over; the centre cylinder (1.75 m) " +
                 "blocks it. Kept above Orb Radius so orbs don't scrape the floor.")]
        [SerializeField] private float _ringHeight = 0.8f;

        [Tooltip("Each ring orb's damage = Damage stat × this.")]
        [SerializeField] private float _ringDamageMultiplier = 0.75f;

        [Header("Shield")]
        [Tooltip("Incoming damage is multiplied by this while the Mangler is moving, the same rule as the Fodder.")]
        [SerializeField, Range(0f, 1f)] private float _movingDamageTakenMultiplier = 0.5f;

        public float AggroRange => _aggroRange;
        public float PreferredMinDistance => _preferredMinDistance;
        public float PreferredMaxDistance => _preferredMaxDistance;
        public float RepositionAngle => _repositionAngle;
        public float RepositionInterval => _repositionInterval;
        public float FirstAttackDelay => _firstAttackDelay;
        public float AttackCooldown => _attackCooldown;
        public FodderProjectile OrbPrefab => _orbPrefab;
        public float OrbSpeed => _orbSpeed;
        public float OrbLifetime => _orbLifetime;
        public float OrbRadius => _orbRadius;
        public float VolleyRange => _volleyRange;
        public float VolleyWindup => _volleyWindup;
        public int VolleyOrbs => _volleyOrbs;
        public float VolleySpread => _volleySpread;
        public float VolleyDamageMultiplier => _volleyDamageMultiplier;
        public float PhaseTwoHealthFraction => _phaseTwoHealthFraction;
        public int PhaseTwoVolleyOrbs => _phaseTwoVolleyOrbs;
        public float PhaseTwoCooldownMultiplier => _phaseTwoCooldownMultiplier;
        public float PhaseTwoSpeedMultiplier => _phaseTwoSpeedMultiplier;
        public float RingChance => _ringChance;
        public float RingWindup => _ringWindup;
        public int RingOrbs => _ringOrbs;
        public float RingHeight => _ringHeight;
        public float RingDamageMultiplier => _ringDamageMultiplier;
        public float MovingDamageTakenMultiplier => _movingDamageTakenMultiplier;

        private void OnValidate()
        {
            _preferredMinDistance = Mathf.Max(0f, _preferredMinDistance);
            _preferredMaxDistance = Mathf.Max(_preferredMinDistance, _preferredMaxDistance);
            _aggroRange = Mathf.Max(_preferredMaxDistance, _aggroRange);
            _repositionInterval = Mathf.Max(0.1f, _repositionInterval);
            _firstAttackDelay = Mathf.Max(0f, _firstAttackDelay);
            _attackCooldown = Mathf.Max(0f, _attackCooldown);
            _orbSpeed = Mathf.Max(0.1f, _orbSpeed);
            _orbLifetime = Mathf.Max(0.1f, _orbLifetime);
            _orbRadius = Mathf.Max(0f, _orbRadius);
            _volleyRange = Mathf.Max(0f, _volleyRange);
            _volleyWindup = Mathf.Max(0f, _volleyWindup);
            _ringWindup = Mathf.Max(0f, _ringWindup);
            _ringHeight = Mathf.Max(_orbRadius + 0.1f, _ringHeight);
        }
    }
}
