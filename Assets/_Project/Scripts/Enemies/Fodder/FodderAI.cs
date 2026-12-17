using System;
using Roguelike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Roguelike.Enemies.Fodder
{
    /// <summary>
    /// Fodder (Robot Peasant) behaviour, DESIGN.md 5.1. Chases the player on the NavMesh while shielded, stops to
    /// grab up close or to fire a <see cref="FodderProjectile"/> at range, and is unshielded while stopped.
    /// Tuning comes from the <see cref="FodderDefinition"/> assigned to <see cref="EnemyHealth"/>.
    /// Speed and damage are read from the enemy's StatBlock each time they're used, so difficulty modifiers apply.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class FodderAI : MonoBehaviour, IWakeable
    {
        // Target searches use physics, so they're spaced out rather than run every frame.
        private const float TargetSearchInterval = 0.25f;

        [Header("Scene setup")]
        [Tooltip("Layers the player is on. Used to find the target.")]
        [SerializeField] private LayerMask _targetMask;

        [Tooltip("Layers that block the Fodder's view for ranged attacks (level geometry).")]
        [SerializeField] private LayerMask _obstacleMask;

        [Tooltip("Where projectiles spawn. Falls back to this object's position if empty.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Start asleep until Wake() is called (ADR 0004: enemies wait until the player enters their room).")]
        [SerializeField] private bool _startAsleep;

        private EnemyHealth _health;
        private NavMeshAgent _agent;
        private FodderDefinition _definition;

        private FodderState _state = FodderState.Idle;
        private Collider _target;
        private IDamageable _targetDamageable;
        private float _nextTargetSearchTime;
        private float _attackEndTime;
        private float _meleeReadyTime;
        private float _rangedReadyTime;

        private readonly Collider[] _overlapBuffer = new Collider[8];

        public FodderState State => _state;
        public bool IsShielded => FodderBrain.IsShielded(_state);

        /// <summary>For visuals and audio: sprite animation, shield effect, attack tells.</summary>
        public event Action<FodderState> StateChanged;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _agent = GetComponent<NavMeshAgent>();
            _definition = _health.Definition as FodderDefinition;

            if (_definition == null)
            {
                Debug.LogError($"{name}: FodderAI needs a FodderDefinition on its EnemyHealth.", this);
                enabled = false;
                return;
            }

            SetState(_startAsleep ? FodderState.Asleep : FodderState.Idle);
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;
        }

        /// <summary>Puts the Fodder to sleep where it stands. The spawner calls this right after placing it.</summary>
        public void Sleep()
        {
            if (_definition != null && _state != FodderState.Dead)
            {
                SetState(FodderState.Asleep);
            }
        }

        /// <summary>Wakes a sleeping Fodder. The spawner calls this when the player enters its room.</summary>
        public void Wake()
        {
            if (_definition != null && _state == FodderState.Asleep)
            {
                SetState(FodderState.Idle);
            }
        }

        private void Update()
        {
            if (_state == FodderState.Asleep || _state == FodderState.Dead || !_agent.enabled)
            {
                return;
            }

            // Attacks are committed: the Fodder stays stopped (and unshielded) until the wind-up finishes.
            if (_state == FodderState.MeleeAttack || _state == FodderState.RangedAttack)
            {
                FaceTarget();
                if (Time.time >= _attackEndTime)
                {
                    FinishAttack();
                }
                return;
            }

            if (!HasValidTarget())
            {
                ClearTarget();
                SearchForTarget();
                if (!HasValidTarget())
                {
                    SetState(FodderState.Idle);
                    return;
                }
            }

            float distance = FlatDistanceTo(_target.bounds.center);
            bool meleeReady = Time.time >= _meleeReadyTime;
            bool rangedReady = Time.time >= _rangedReadyTime;

            // The line-of-sight raycast only matters when a shot is actually possible.
            bool inRangedBand = distance > _definition.MeleeRange && distance <= _definition.RangedRange;
            bool hasLineOfSight = inRangedBand && rangedReady && HasLineOfSight();

            FodderState next = FodderBrain.ChooseState(
                distance,
                _definition.MeleeRange,
                _definition.RangedRange,
                hasLineOfSight,
                meleeReady,
                rangedReady);

            SetState(next);

            if (_state == FodderState.Moving)
            {
                _agent.speed = _health.Stats.Get(StatType.MoveSpeed);
                if (_agent.isOnNavMesh)
                {
                    _agent.SetDestination(_target.transform.position);
                }
            }
            else
            {
                FaceTarget();
            }
        }

        private void SetState(FodderState state)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;

            switch (state)
            {
                case FodderState.Moving:
                    ResumeAgent();
                    break;
                case FodderState.MeleeAttack:
                    StopAgent();
                    _attackEndTime = Time.time + _definition.MeleeWindup;
                    break;
                case FodderState.RangedAttack:
                    StopAgent();
                    _attackEndTime = Time.time + _definition.RangedWindup;
                    break;
                default:
                    StopAgent();
                    break;
            }

            _health.IncomingDamageMultiplier =
                FodderBrain.IncomingDamageMultiplier(state, _definition.MovingDamageTakenMultiplier);

            StateChanged?.Invoke(state);
        }

        private void FinishAttack()
        {
            if (_state == FodderState.MeleeAttack)
            {
                _meleeReadyTime = Time.time + _definition.MeleeCooldown;
                LandMelee();
            }
            else
            {
                _rangedReadyTime = Time.time + _definition.RangedCooldown;
                FireProjectile();
            }

            // Re-decide next frame from a neutral state.
            SetState(FodderState.Idle);
        }

        private void LandMelee()
        {
            // The player can dodge the grab by getting out of reach during the wind-up.
            if (!HasValidTarget() || FlatDistanceTo(_target.bounds.center) > _definition.MeleeReach)
            {
                return;
            }

            Vector3 hitPoint = _target.ClosestPointOnBounds(transform.position);
            Vector3 hitNormal = (transform.position - hitPoint).normalized;
            float damage = _health.Stats.Get(StatType.Damage) * _definition.MeleeDamageMultiplier;
            _targetDamageable.TakeDamage(damage, hitPoint, hitNormal, this);
        }

        private void FireProjectile()
        {
            if (!HasValidTarget())
            {
                return;
            }

            if (_definition.ProjectilePrefab == null)
            {
                Debug.LogWarning($"{name}: FodderDefinition has no Projectile Prefab, so the ranged attack does nothing.", this);
                return;
            }

            Vector3 origin = MuzzlePosition();
            Vector3 direction = _target.bounds.center - origin;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            FodderProjectile projectile = Instantiate(
                _definition.ProjectilePrefab,
                origin,
                Quaternion.LookRotation(direction, Vector3.up));

            projectile.Launch(
                direction,
                _definition.ProjectileSpeed,
                _health.Stats.Get(StatType.Damage) * _definition.RangedDamageMultiplier,
                _definition.ProjectileLifetime,
                _definition.ProjectileRadius,
                transform,
                this);
        }

        private bool HasLineOfSight()
        {
            if (_obstacleMask.value == 0)
            {
                return true;
            }

            return !Physics.Linecast(MuzzlePosition(), _target.bounds.center, _obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private void SearchForTarget()
        {
            if (Time.time < _nextTargetSearchTime || _targetMask.value == 0)
            {
                return;
            }

            _nextTargetSearchTime = Time.time + TargetSearchInterval;

            int hits = Physics.OverlapSphereNonAlloc(
                transform.position, _definition.AggroRange, _overlapBuffer, _targetMask, QueryTriggerInteraction.Ignore);

            float closestSqrDistance = float.MaxValue;

            for (int i = 0; i < hits; i++)
            {
                Collider candidate = _overlapBuffer[i];
                if (candidate == null || candidate.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = candidate.GetComponentInParent<IDamageable>();
                if (damageable == null || damageable.IsDead)
                {
                    continue;
                }

                float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    _target = candidate;
                    _targetDamageable = damageable;
                }
            }
        }

        private bool HasValidTarget()
        {
            return _target != null
                && _target.gameObject.activeInHierarchy
                && _targetDamageable != null
                && !_targetDamageable.IsDead;
        }

        private void ClearTarget()
        {
            _target = null;
            _targetDamageable = null;
        }

        private float FlatDistanceTo(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        private Vector3 MuzzlePosition()
        {
            return _muzzle != null ? _muzzle.position : transform.position;
        }

        private void FaceTarget()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 direction = _target.bounds.center - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private void StopAgent()
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }

        private void ResumeAgent()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
            }
        }

        private void OnDied()
        {
            SetState(FodderState.Dead);
            _agent.enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            var health = GetComponent<EnemyHealth>();
            var definition = health != null ? health.Definition as FodderDefinition : null;
            if (definition == null)
            {
                return;
            }

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, definition.MeleeRange);
            Gizmos.color = new Color(1f, 0.6f, 0f);
            Gizmos.DrawWireSphere(transform.position, definition.RangedRange);
        }
    }
}
