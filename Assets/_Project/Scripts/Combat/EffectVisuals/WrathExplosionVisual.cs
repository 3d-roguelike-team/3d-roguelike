using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Holy cross (Wrath): a burst where a cursed enemy explodes, sized to the explosion's real damage radius.
    /// Swap the art in the Inspector (Look), or delete this component to remove the visual.
    /// </summary>
    public class WrathExplosionVisual : MonoBehaviour
    {
        [SerializeField] private SpriteEffectLook _look = new SpriteEffectLook
        {
            WorldSize = 1f,
            FramesPerSecond = 16f,
            // Pause briefly on the biggest cross (frame 2) so it's easy to notice.
            HoldFrame = 2,
            HoldSeconds = 0.12f,
        };

        [Tooltip("On: the burst is as wide as the damage radius (times the number below). Off: always World Size.")]
        [SerializeField] private bool _matchDamageRadius = true;
        [SerializeField] private float _sizePerDiameter = 1f;
        [SerializeField] private float _heightOffset = 0.5f;

        private SpriteEffectPool _pool;

        private void Awake() => _pool = new SpriteEffectPool(transform, _look);
        private void OnEnable() => CombatEffectEvents.WrathExploded += OnExploded;
        private void OnDisable() => CombatEffectEvents.WrathExploded -= OnExploded;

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
