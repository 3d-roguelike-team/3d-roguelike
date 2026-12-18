using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// Drives the cannon's first-person sprite (Cannon.aseprite): it loops Idle, plays Shoot once each time the
    /// cannon fires, then goes back to Idle. Put it on the CannonSprite object and point it at the Cannon Gun.
    /// The state names match the tags in the Aseprite file; the importer names each animation after its tag.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CannonSpriteAnimator : MonoBehaviour
    {
        private const string IdleStateName = "Idle";
        private const string ShootStateName = "Shoot";

        private static readonly int IdleState = Animator.StringToHash(IdleStateName);
        private static readonly int ShootState = Animator.StringToHash(ShootStateName);

        [Tooltip("The cannon whose shots play the Shoot animation (Weapon_Cannon).")]
        [SerializeField] private CannonGun _cannon;

        [Tooltip("The Animator the Aseprite importer added. Empty = the first one on this object or its children.")]
        [SerializeField] private Animator _animator;

        private bool _isShooting;

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_animator == null || _cannon == null)
            {
                Debug.LogError($"{name}: CannonSpriteAnimator needs a Cannon Gun and an Animator.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _cannon.Fired += OnFired;

            // Re-enabled later (not the first frame): the Animator is ready, so reset to Idle now.
            if (_animator.isInitialized)
            {
                PlayIdle();
            }
        }

        private void Start()
        {
            // The importer starts on the first tag (Shoot), so pick Idle explicitly once the Animator is ready.
            if (_animator.HasState(0, IdleState) && _animator.HasState(0, ShootState))
            {
                PlayIdle();
                return;
            }

            Debug.LogError($"{name}: the Animator needs '{IdleStateName}' and '{ShootStateName}' states (Aseprite tags).", this);
            enabled = false;
        }

        private void OnDisable()
        {
            _cannon.Fired -= OnFired;
        }

        private void Update()
        {
            if (!_isShooting)
            {
                return;
            }

            // Shoot may be imported as a looping clip, so leave it after one full play-through rather than waiting
            // for it to end on its own.
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == ShootState && state.normalizedTime >= 1f)
            {
                PlayIdle();
            }
        }

        private void OnFired()
        {
            // Restart from the first frame even if a shot is still playing.
            _animator.Play(ShootState, 0, 0f);
            _isShooting = true;
        }

        private void PlayIdle()
        {
            _animator.Play(IdleState, 0, 0f);
            _isShooting = false;
        }
    }
}
