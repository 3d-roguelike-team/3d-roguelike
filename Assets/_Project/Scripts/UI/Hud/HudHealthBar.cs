using Roguelike.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguelike.UI.Hud
{
    /// <summary>
    /// The player's health bar on the HUD. Reads any <see cref="IDamageable"/> (drag the Player's PlayerHealth in),
    /// so UI never references the Player module. A second "trail" bar holds the old value for a moment and then
    /// drains down to the new one, so the player can see how big a hit was.
    /// Values are read every frame: IDamageable has no change event, and it's two numbers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudHealthBar : MonoBehaviour
    {
        [Tooltip("The component that implements IDamageable: the Player's PlayerHealth.")]
        [SerializeField] private MonoBehaviour _target;

        [Tooltip("Image Type = Filled, Fill Method = Horizontal. Shows current health.")]
        [SerializeField] private Image _fill;

        [Tooltip("Optional. Same setup as Fill, placed behind it in a lighter colour. Shows recent damage.")]
        [SerializeField] private Image _trailFill;

        [Tooltip("Optional. Shows \"current / max\".")]
        [SerializeField] private TMP_Text _label;

        [Header("Look")]
        [Tooltip("Fill colour by health fraction: left = empty, right = full.")]
        [SerializeField] private Gradient _fillColor = DefaultGradient();

        [Tooltip("Seconds the trail waits after a hit before draining.")]
        [SerializeField, Min(0f)] private float _trailDelay = 0.4f;

        [Tooltip("How much of the bar the trail drains per second.")]
        [SerializeField, Min(0.01f)] private float _trailSpeed = 0.8f;

        private IDamageable _damageable;
        private float _shownFraction = -1f;
        private float _trailFraction = 1f;
        private float _trailMoveTime;
        private int _shownCurrent = -1;
        private int _shownMax = -1;

        private void Awake()
        {
            // Dragging the Player object in may pick another of its components, so look on that object too.
            _damageable = _target as IDamageable;
            if (_damageable == null && _target != null)
            {
                _damageable = _target.GetComponent<IDamageable>();
            }

            if (_damageable == null || _fill == null)
            {
                Debug.LogError($"{name}: HudHealthBar needs a Target that implements IDamageable (PlayerHealth) and a Fill image.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            float max = _damageable.MaxHealth;
            float current = Mathf.Max(0f, _damageable.CurrentHealth);
            float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (!Mathf.Approximately(fraction, _shownFraction))
            {
                // Healing moves the trail up with the bar; damage leaves it behind for a moment.
                if (fraction > _trailFraction || _shownFraction < 0f)
                {
                    _trailFraction = fraction;
                }
                else if (fraction < _shownFraction)
                {
                    _trailMoveTime = Time.unscaledTime + _trailDelay;
                }

                _shownFraction = fraction;
                _fill.fillAmount = fraction;
                _fill.color = _fillColor.Evaluate(fraction);
            }

            if (_trailFill != null)
            {
                if (_trailFraction > fraction && Time.unscaledTime >= _trailMoveTime)
                {
                    _trailFraction = Mathf.MoveTowards(_trailFraction, fraction, _trailSpeed * Time.unscaledDeltaTime);
                }

                _trailFill.fillAmount = _trailFraction;
            }

            UpdateLabel(current, max);
        }

        private void UpdateLabel(float current, float max)
        {
            if (_label == null)
            {
                return;
            }

            // Rounded up, so the bar never says 0 while the player is still alive.
            int shownCurrent = Mathf.CeilToInt(current);
            int shownMax = Mathf.RoundToInt(max);
            if (shownCurrent == _shownCurrent && shownMax == _shownMax)
            {
                return;
            }

            _shownCurrent = shownCurrent;
            _shownMax = shownMax;
            _label.SetText("{0} / {1}", shownCurrent, shownMax);
        }

        private static Gradient DefaultGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.85f, 0.15f, 0.15f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.75f, 0.2f), 0.5f),
                    new GradientColorKey(new Color(0.35f, 0.85f, 0.35f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }
    }
}
