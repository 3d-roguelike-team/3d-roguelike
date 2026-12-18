using UnityEngine;

namespace Roguelike.Enemies.Mangler
{
    /// <summary>
    /// Plays the Mangler's sprite animations (from Mangler.aseprite's tags) to match what <see cref="ManglerAI"/> is
    /// doing: Moving while it walks, Shooting Orb while it winds up a volley or ring, Idle otherwise.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ManglerSpriteAnimator : MonoBehaviour
    {
        // Animator state names = the Aseprite tag names.
        private const string IdleState = "Idle";
        private const string MovingState = "Moving";
        private const string ShootingState = "Shooting Orb";

        private static readonly int IdleHash = Animator.StringToHash(IdleState);
        private static readonly int MovingHash = Animator.StringToHash(MovingState);
        private static readonly int ShootingHash = Animator.StringToHash(ShootingState);

        [SerializeField] private ManglerAI _mangler;

        [Tooltip("The Animator on the Mangler.aseprite visual. Found in children if empty.")]
        [SerializeField] private Animator _animator;

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_mangler == null || _animator == null)
            {
                Debug.LogError($"{name}: ManglerSpriteAnimator needs a ManglerAI and an Animator.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _mangler.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            _mangler.StateChanged -= OnStateChanged;
        }

        private void Start()
        {
            // Checked here rather than in Awake, because the Animator may not be initialized yet then.
            foreach (int hash in new[] { IdleHash, MovingHash, ShootingHash })
            {
                if (!_animator.HasState(0, hash))
                {
                    Debug.LogWarning($"{name}: the Animator is missing one of the states " +
                                     $"'{IdleState}', '{MovingState}', '{ShootingState}' (the Aseprite tag names).", this);
                    break;
                }
            }

            OnStateChanged(_mangler.State);
        }

        private void OnStateChanged(ManglerState state)
        {
            if (!_animator.isInitialized)
            {
                return;
            }

            switch (state)
            {
                case ManglerState.Moving:
                    _animator.Play(MovingHash, 0);
                    break;
                case ManglerState.Volley:
                case ManglerState.Ring:
                    // Restart, so every attack shows its full tell.
                    _animator.Play(ShootingHash, 0, 0f);
                    break;
                case ManglerState.Dead:
                    break;
                default:
                    _animator.Play(IdleHash, 0);
                    break;
            }
        }
    }
}
