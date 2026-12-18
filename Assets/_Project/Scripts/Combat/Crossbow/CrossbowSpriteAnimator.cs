using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// Drives the crossbow's first-person sprite (Crossbow.aseprite). It shows the idle frame (frame 0, which has
    /// no Aseprite tag), plays the "Shooting" tag once each time the crossbow fires, then returns to idle.
    /// Put it on the CrossbowSprite object and point it at the Crossbow Gun. Frame timings come from the Aseprite file.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrossbowSpriteAnimator : MonoBehaviour
    {
        private const string ShootStateName = "Shooting";

        private static readonly int ShootState = Animator.StringToHash(ShootStateName);

        [Tooltip("The crossbow whose shots play the Shooting animation (Weapon_Crossbow).")]
        [SerializeField] private CrossbowGun _crossbow;

        [Tooltip("The Animator the Aseprite importer added. Empty = the first one on this object or its children.")]
        [SerializeField] private Animator _animator;

        [Tooltip("The SpriteRenderer the Aseprite importer added. Empty = the first one on this object or its children.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("Frame shown while not shooting (Crossbow.aseprite Frame_0).")]
        [SerializeField] private Sprite _idleSprite;

        private bool _isShooting;

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_animator == null || _renderer == null || _crossbow == null)
            {
                Debug.LogError($"{name}: CrossbowSpriteAnimator needs a Crossbow Gun, an Animator and a SpriteRenderer.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _crossbow.Fired += OnFired;
            ShowIdle();
        }

        private void Start()
        {
            if (!_animator.HasState(0, ShootState))
            {
                Debug.LogError($"{name}: the Animator needs a '{ShootStateName}' state (Aseprite tag).", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            _crossbow.Fired -= OnFired;
        }

        private void Update()
        {
            if (!_isShooting)
            {
                return;
            }

            // The clip may be imported as looping, so stop after one full play-through.
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == ShootState && state.normalizedTime >= 1f)
            {
                ShowIdle();
            }
        }

        private void OnFired()
        {
            // Restart from the first frame even if a shot is still playing.
            _animator.enabled = true;
            _animator.Play(ShootState, 0, 0f);
            _isShooting = true;
        }

        private void ShowIdle()
        {
            // The Animator only knows the Shooting clip, so switch it off and hold the idle frame.
            _animator.enabled = false;
            _isShooting = false;
            if (_idleSprite != null)
            {
                _renderer.sprite = _idleSprite;
            }
        }
    }
}
