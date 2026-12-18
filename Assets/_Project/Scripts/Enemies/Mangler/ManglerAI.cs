using System;
using Roguelike.Core;
using Roguelike.Enemies.Fodder;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Roguelike.Enemies.Mangler
{
    /// <summary>
    /// Mangler boss behaviour (DESIGN.md 5.2). Circles the player on the NavMesh at a middle distance while shielded,
    /// then stops (unshielded) to fire an aimed fan of orbs. Below half health it enters phase 2: bigger volleys,
    /// shorter cooldowns, faster movement, and a low ring of orbs in every direction that the player jumps over or
    /// hides from behind the arena's centre cylinder.
    /// Tuning comes from the <see cref="ManglerDefinition"/> assigned to <see cref="EnemyHealth"/>.
    /// Speed and damage are read from the enemy's StatBlock each time they're used, so difficulty modifiers apply.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class ManglerAI : MonoBehaviour, IWakeable
    {
        // Target searches use physics, so they're spaced out rather than run every frame.
        private const float TargetSearchInterval = 0.25f;

        // How far from a wanted spot the NavMesh may be and still count, and how many spots to try.
        private const float NavMeshSampleDistance = 5f;
        private const int RepositionAttempts = 4;

        [Header("Scene setup")]
        [Tooltip("Layers the player is on. Used to find the target.")]
        [SerializeField] private LayerMask _targetMask;

        [Tooltip("Layers that block the Mangler's view for volleys (level geometry).")]
        [SerializeField] private LayerMask _obstacleMask;

        [Tooltip("Where volley orbs spawn. Falls back to this object's position if empty. Ring orbs spawn at Ring Height instead.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Start asleep until Wake() is called (ADR 0004: enemies wait until the player enters their room).")]
        [SerializeField] private bool _startAsleep;

        private EnemyHealth _health;
        private NavMeshAgent _agent;
        private ManglerDefinition _definition;

        private ManglerState _state = ManglerState.Idle;
        private bool _phaseTwo;
        private Collider _target;
        private IDamageable _targetDamageable;
        private float _nextTargetSearchTime;
        private float _nextRepositionTime;
        private float _attackEndTime;
        private float _attackReadyTime;

        private readonly Collider[] _overlapBuffer = new Collider[8];

        public ManglerState State => _state;
        public bool IsPhaseTwo => _phaseTwo;
        public bool IsShielded => ManglerBrain.IsShielded(_state);

        /// <summary>For visuals and audio: sprite animation, shield effect, attack tells.</summary>
        public event Action<ManglerState> StateChanged;

        /// <summary>Raised once, when health first drops to the phase 2 threshold. For a roar, a flash, music.</summary>
        public event Action PhaseTwoStarted;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _agent = GetComponent<NavMeshAgent>();
            _definition = _health.Definition as ManglerDefinition;

            if (_definition == null)
            {
                Debug.LogError($"{name}: ManglerAI needs a ManglerDefinition on its EnemyHealth.", this);
                enabled = false;
                return;
            }

            _attackReadyTime = Time.time + _definition.FirstAttackDelay;
            SetState(_startAsleep ? ManglerState.Asleep : ManglerState.Idle);
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;
        }

        /// <summary>Puts the Mangler to sleep where it stands. The spawner calls this right after placing it.</summary>
        public void Sleep()
        {
            if (_definition != null && _state != ManglerState.Dead)
            {
                SetState(ManglerState.Asleep);
            }
        }

        /// <summary>Wakes a sleeping Mangler. The spawner calls this when the player enters the boss room.</summary>
        public void Wake()
        {
            if (_definition != null && _state == ManglerState.Asleep)
            {
                _attackReadyTime = Time.time + _definition.FirstAttackDelay;
                SetState(ManglerState.Idle);
            }
        }

        private void Update()
        {
            if (_state == ManglerState.Asleep || _state == ManglerState.Dead || !_agent.enabled)
            {
                return;
            }

            // Checked only while awake: the spawner changes max health (difficulty) and heals while it sleeps.
            if (!_phaseTwo && ManglerBrain.IsPhaseTwo(_health.CurrentHealth, _health.MaxHealth, _definition.PhaseTwoHealthFraction))
            {
                _phaseTwo = true;
                PhaseTwoStarted?.Invoke();
            }

            // Attacks are committed: the Mangler stays stopped (and unshielded) until the wind-up finishes.
            if (_state == ManglerState.Volley || _state == ManglerState.Ring)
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
                    SetState(ManglerState.Idle);
                    return;
                }
            }

            ManglerState next = ManglerState.Moving;
            if (Time.time >= _attackReadyTime)
            {
                // Line of sight and the ring roll only matter when an attack can actually start.
                float distance = FlatDistanceTo(_target.bounds.center);
                bool hasLineOfSight = distance <= _definition.VolleyRange && HasLineOfSight();

                next = ManglerBrain.ChooseState(
                    distance,
                    _definition.VolleyRange,
                    hasLineOfSight,
                    attackReady: true,
                    _phaseTwo,
                    Random.value,
                    _definition.RingChance);
            }

            SetState(next);

            if (_state == ManglerState.Moving)
            {
                float speed = _health.Stats.Get(StatType.MoveSpeed);
                _agent.speed = _phaseTwo ? speed * _definition.PhaseTwoSpeedMultiplier : speed;
                UpdateReposition();
            }
        }

        private void SetState(ManglerState state)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;

            switch (state)
            {
                case ManglerState.Moving:
                    ResumeAgent();
                    // Pick a fresh spot straight away rather than finishing an old path.
                    _nextRepositionTime = 0f;
                    break;
                case ManglerState.Volley:
                    StopAgent();
                    _attackEndTime = Time.time + _definition.VolleyWindup;
                    break;
                case ManglerState.Ring:
                    StopAgent();
                    _attackEndTime = Time.time + _definition.RingWindup;
                    break;
                default:
                    StopAgent();
                    break;
            }

            _health.IncomingDamageMultiplier =
                ManglerBrain.IncomingDamageMultiplier(state, _definition.MovingDamageTakenMultiplier);

            StateChanged?.Invoke(state);
        }

        private void FinishAttack()
        {
            if (_state == ManglerState.Volley)
            {
                FireVolley();
            }
            else
            {
                FireRing();
            }

            float cooldown = _definition.AttackCooldown;
            _attackReadyTime = Time.time + (_phaseTwo ? cooldown * _definition.PhaseTwoCooldownMultiplier : cooldown);

            // Re-decide next frame from a neutral state.
            SetState(ManglerState.Idle);
        }

        private void FireVolley()
        {
            if (!HasValidTarget())
            {
                return;
            }

            Vector3 origin = MuzzlePosition();
            Vector3 aim = _target.bounds.center - origin;
            if (aim.sqrMagnitude < 0.0001f)
            {
                return;
            }

            int count = _phaseTwo ? _definition.PhaseTwoVolleyOrbs : _definition.VolleyOrbs;
            float damage = _health.Stats.Get(StatType.Damage) * _definition.VolleyDamageMultiplier;

            for (int i = 0; i < count; i++)
            {
                float angle = ManglerBrain.FanAngle(i, count, _definition.VolleySpread);
                LaunchOrb(origin, Quaternion.AngleAxis(angle, Vector3.up) * aim, damage);
            }
        }

        private void FireRing()
        {
            Vector3 origin = transform.position + Vector3.up * _definition.RingHeight;
            float damage = _health.Stats.Get(StatType.Damage) * _definition.RingDamageMultiplier;
            int count = _definition.RingOrbs;

            for (int i = 0; i < count; i++)
            {
                float angle = ManglerBrain.RingAngle(i, count);
                LaunchOrb(origin, Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward, damage);
            }
        }

        private void LaunchOrb(Vector3 origin, Vector3 direction, float damage)
        {
            if (_definition.OrbPrefab == null)
            {
                Debug.LogWarning($"{name}: ManglerDefinition has no Orb Prefab, so attacks do nothing.", this);
                return;
            }

            FodderProjectile orb = Instantiate(
                _definition.OrbPrefab,
                origin,
                Quaternion.LookRotation(direction, Vector3.up));

            orb.Launch(
                direction,
                _definition.OrbSpeed,
                damage,
                _definition.OrbLifetime,
                _definition.OrbRadius,
                transform,
                this);
        }

        private void UpdateReposition()
        {
            if (!_agent.isOnNavMesh)
            {
                return;
            }

            bool arrived = !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.5f;
            if (!arrived && Time.time < _nextRepositionTime)
            {
                return;
            }

            _nextRepositionTime = Time.time + _definition.RepositionInterval;

            Vector3 playerPosition = _target.transform.position;
            Vector3 away = transform.position - playerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
            {
                away = transform.forward;
            }

            away.Normalize();

            // Try a few spots around the player at a comfortable distance; the arena's walls and cylinder rule some out.
            for (int attempt = 0; attempt < RepositionAttempts; attempt++)
            {
                float angle = Random.Range(-_definition.RepositionAngle, _definition.RepositionAngle);
                float distance = Random.Range(_definition.PreferredMinDistance, _definition.PreferredMaxDistance);
                Vector3 wanted = playerPosition + Quaternion.AngleAxis(angle, Vector3.up) * away * distance;

                if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, NavMeshSampleDistance, _agent.areaMask))
                {
                    _agent.SetDestination(hit.position);
                    return;
                }
            }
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
            SetState(ManglerState.Dead);
            _agent.enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            var health = GetComponent<EnemyHealth>();
            var definition = health != null ? health.Definition as ManglerDefinition : null;
            if (definition == null)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, definition.PreferredMinDistance);
            Gizmos.DrawWireSphere(transform.position, definition.PreferredMaxDistance);
            Gizmos.color = new Color(1f, 0.6f, 0f);
            Gizmos.DrawWireSphere(transform.position, definition.VolleyRange);
        }
    }
}
