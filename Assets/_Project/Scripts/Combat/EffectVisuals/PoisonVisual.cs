using System.Collections.Generic;
using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Poison tipped (Envy): looping bubbles on a poisoned enemy for as long as the poison lasts.
    /// Hitting it again refreshes the timer instead of stacking more bubbles.
    /// Swap the art in the Inspector (Look), or delete this component to remove the visual.
    /// </summary>
    public class PoisonVisual : MonoBehaviour
    {
        [SerializeField] private SpriteEffectLook _look = new SpriteEffectLook { WorldSize = 0.8f, FramesPerSecond = 8f };
        [SerializeField] private EnemyAnchor _anchor = EnemyAnchor.Center;
        [SerializeField] private float _extraHeight = 0.2f;

        private SpriteEffectPool _pool;
        private readonly Dictionary<Component, FlipbookSprite> _active = new Dictionary<Component, FlipbookSprite>();
        private readonly List<Component> _toRemove = new List<Component>();

        private void Awake() => _pool = new SpriteEffectPool(transform, _look, OnSpriteFinished);
        private void OnEnable() => CombatEffectEvents.PoisonApplied += OnPoisoned;
        private void OnDisable() => CombatEffectEvents.PoisonApplied -= OnPoisoned;

        private void OnPoisoned(Component enemy, float duration)
        {
            if (_pool.IsEmpty || enemy == null)
            {
                return;
            }

            if (_active.TryGetValue(enemy, out FlipbookSprite existing) && existing.IsPlaying)
            {
                existing.ExtendTo(duration);
                return;
            }

            Vector3 offset = EnemyAnchorUtility.GetOffset(enemy, _anchor, _extraHeight);
            FlipbookSprite sprite = _pool.Get();
            sprite.Play(Vector3.zero, 1f, _look.Tint, true, duration, enemy.transform, offset);
            _active[enemy] = sprite;
        }

        private void OnSpriteFinished(FlipbookSprite sprite)
        {
            _toRemove.Clear();
            foreach (KeyValuePair<Component, FlipbookSprite> pair in _active)
            {
                if (pair.Value == sprite || pair.Key == null)
                {
                    _toRemove.Add(pair.Key);
                }
            }

            foreach (Component key in _toRemove)
            {
                _active.Remove(key);
            }
        }
    }
}
