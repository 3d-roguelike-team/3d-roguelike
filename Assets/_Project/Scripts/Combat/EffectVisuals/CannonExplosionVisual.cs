using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Cannonball burst, sized to the cannon's real splash radius. Placeholder: reuses the Wrath explosion
    /// frames with an orange tint. Swap the art in the Inspector (Look), or delete this component to remove it.
    /// </summary>
    public class CannonExplosionVisual : MonoBehaviour
    {
        [SerializeField] private SpriteEffectLook _look = new SpriteEffectLook
        {
            WorldSize = 1f,
            FramesPerSecond = 18f,
            Tint = new Color(1f, 0.6f, 0.25f),
        };

        [Tooltip("On: the burst is as wide as the splash radius (times the number below). Off: always World Size.")]
        [SerializeField] private bool _matchDamageRadius = true;
        [SerializeField] private float _sizePerDiameter = 1f;
        [SerializeField] private float _heightOffset = 0.3f;

        private SpriteEffectPool _pool;

        private void Awake() => _pool = new SpriteEffectPool(transform, _look);
        private void OnEnable() => CombatEffectEvents.CannonExploded += OnExploded;
        private void OnDisable() => CombatEffectEvents.CannonExploded -= OnExploded;

        private void OnExploded(Vector3 position, float radius)
        {
            if (_pool.IsEmpty)
            {
                return;
            }

            float size = _matchDamageRadius ? radius * 2f * _sizePerDiameter / _look.WorldSize : 1f;
            _pool.Get().Play(position + Vector3.up * _heightOffset, size, _look.Tint, false, _look.OneShotDuration);
        }
    }
}
