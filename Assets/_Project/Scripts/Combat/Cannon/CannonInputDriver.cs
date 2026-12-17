using UnityEngine;
using UnityEngine.InputSystem;

namespace Roguelike.Combat
{
    /// <summary>
    /// Fires the cannon from its own key, separate from the crossbow's mouse button (like jump or slide).
    /// One press = one shot. Holding the key does nothing extra.
    ///
    /// By default it makes its own input action from the bindings below (Q on keyboard, left bumper on a
    /// gamepad), so the shared InputSystem_Actions asset doesn't need to change. If the team later adds a
    /// "FireCannon" action to that asset, drag it into Fire Action Override and the bindings here are ignored.
    /// </summary>
    public class CannonInputDriver : MonoBehaviour
    {
        [SerializeField] private CannonGun _cannon;

        [Tooltip("Optional. An action from the team's input asset. Leave empty to use the bindings below.")]
        [SerializeField] private InputActionReference _fireActionOverride;

        [Tooltip("Input System paths, for example <Keyboard>/q, <Keyboard>/f or <Mouse>/rightButton. Empty = unused.")]
        [SerializeField] private string _keyboardBinding = "<Keyboard>/q";
        [SerializeField] private string _gamepadBinding = "<Gamepad>/leftShoulder";

        private InputAction _ownAction;
        private InputAction _activeAction;

        private void Awake()
        {
            if (_cannon == null)
            {
                _cannon = GetComponent<CannonGun>();
            }
        }

        private void OnEnable()
        {
            _activeAction = _fireActionOverride != null && _fireActionOverride.action != null
                ? _fireActionOverride.action
                : GetOwnAction();

            _activeAction.performed += OnFirePerformed;
            _activeAction.Enable();
        }

        private void OnDisable()
        {
            if (_activeAction == null)
            {
                return;
            }

            _activeAction.performed -= OnFirePerformed;
            // Only switch off our own action; a shared one may be used by other scripts.
            if (_activeAction == _ownAction)
            {
                _ownAction.Disable();
            }

            _activeAction = null;
        }

        private void OnDestroy()
        {
            _ownAction?.Dispose();
        }

        private InputAction GetOwnAction()
        {
            if (_ownAction == null)
            {
                _ownAction = new InputAction("FireCannon", InputActionType.Button);
                if (!string.IsNullOrEmpty(_keyboardBinding))
                {
                    _ownAction.AddBinding(_keyboardBinding);
                }

                if (!string.IsNullOrEmpty(_gamepadBinding))
                {
                    _ownAction.AddBinding(_gamepadBinding);
                }
            }

            return _ownAction;
        }

        private void OnFirePerformed(InputAction.CallbackContext context)
        {
            if (_cannon != null)
            {
                _cannon.TryFire();
            }
        }
    }
}
