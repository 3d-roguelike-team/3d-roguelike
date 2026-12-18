using Roguelike.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguelike.UI.Hud
{
    /// <summary>
    /// A weapon's cooldown icon on the HUD, such as the cannon's. Reads any <see cref="IWeapon"/> (drag the
    /// Weapon_Cannon's CannonGun in), so UI never references the Combat module. While the weapon reloads, the fill
    /// sweeps from empty to full in the cooling colour; when it's ready it turns the ready colour and pops once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudWeaponCooldown : MonoBehaviour
    {
        [Tooltip("The component that implements IWeapon: the Weapon_Cannon's CannonGun.")]
        [SerializeField] private MonoBehaviour _weapon;

        [Tooltip("Image Type = Filled (Radial 360 for a round icon, or Horizontal for a bar). Shows reload progress.")]
        [SerializeField] private Image _fill;

        [Tooltip("Optional. Shown only while ready, e.g. the key to press (\"Q\").")]
        [SerializeField] private TMP_Text _readyLabel;

        [Tooltip("Optional. Scaled up briefly when the weapon becomes ready. Defaults to this object.")]
        [SerializeField] private RectTransform _popTarget;

        [Header("Look")]
        [SerializeField] private Color _coolingColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color _readyColor = new Color(1f, 0.7f, 0.2f, 1f);

        [Tooltip("How much bigger the icon gets when ready (0.2 = 20%).")]
        [SerializeField, Min(0f)] private float _popScale = 0.2f;

        [SerializeField, Min(0.01f)] private float _popDuration = 0.25f;

        private IWeapon _iWeapon;
        private bool _wasReady;
        private float _popEndTime;
        private Vector3 _baseScale;

        private void Awake()
        {
            // Dragging the weapon object in may pick another of its components, so look on that object too.
            _iWeapon = _weapon as IWeapon;
            if (_iWeapon == null && _weapon != null)
            {
                _iWeapon = _weapon.GetComponent<IWeapon>();
            }

            if (_iWeapon == null || _fill == null)
            {
                Debug.LogError($"{name}: HudWeaponCooldown needs a Weapon that implements IWeapon (CannonGun) and a Fill image.", this);
                enabled = false;
                return;
            }

            if (_popTarget == null)
            {
                _popTarget = transform as RectTransform;
            }

            _baseScale = _popTarget != null ? _popTarget.localScale : Vector3.one;
            _wasReady = true;
            ShowReady(true);
        }

        private void Update()
        {
            // Ready = not reloading and something left to fire. The cannon reloads right after every shot.
            bool ready = !_iWeapon.IsReloading && _iWeapon.CurrentAmmo > 0;

            if (ready != _wasReady)
            {
                _wasReady = ready;
                ShowReady(ready);
                if (ready)
                {
                    _popEndTime = Time.unscaledTime + _popDuration;
                }
            }

            if (!ready)
            {
                _fill.fillAmount = _iWeapon.IsReloading ? _iWeapon.ReloadProgress : 0f;
            }

            UpdatePop();
        }

        private void ShowReady(bool ready)
        {
            _fill.color = ready ? _readyColor : _coolingColor;
            if (ready)
            {
                _fill.fillAmount = 1f;
            }

            if (_readyLabel != null)
            {
                _readyLabel.enabled = ready;
            }
        }

        private void UpdatePop()
        {
            if (_popTarget == null)
            {
                return;
            }

            float remaining = _popEndTime - Time.unscaledTime;
            if (remaining <= 0f)
            {
                _popTarget.localScale = _baseScale;
                return;
            }

            // Up and back down over the pop's duration.
            float t = 1f - remaining / _popDuration;
            _popTarget.localScale = _baseScale * (1f + _popScale * Mathf.Sin(t * Mathf.PI));
        }
    }
}
