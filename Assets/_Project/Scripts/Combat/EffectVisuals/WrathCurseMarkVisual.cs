using System.Collections.Generic;
using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Holy cross (Wrath): a floating mark over every cursed enemy, until it dies (and explodes)
    /// or a cannon hit sets the curse off early.
    /// Swap the art in the Inspector (Look), or delete this component to remove the visual.
    /// </summary>
    public class WrathCurseMarkVisual : MonoBehaviour
    {
        [SerializeField] private SpriteEffectLook _look = new SpriteEffectLook { WorldSize = 0.5f, FramesPerSecond = 6f };
        [SerializeField] private EnemyAnchor _anchor = EnemyAnchor.AboveHead;
        [SerializeField] private float _extraHeight = 0.4f;

        private SpriteEffectPool _pool;
        private readonly Dictionary<Component, FlipbookSprite> _active = new Dictionary<Component, FlipbookSprite>();
        private readonly List<Component> _toRemove = new List<Component>();

        private void Awake() => _pool = new SpriteEffectPool(transform, _look, OnSpriteFinished);

        private void OnEnable()
        {
            CombatEffectEvents.WrathCursed += OnCursed;
            CombatEffectEvents.WrathCurseRemoved += OnCurseRemoved;
        }

        private void OnDisable()
        {
            CombatEffectEvents.WrathCursed -= OnCursed;
            CombatEffectEvents.WrathCurseRemoved -= OnCurseRemoved;
        }

        private void OnCursed(Component enemy)
        {
            if (_pool.IsEmpty || enemy == null)
            {
                return;
            }

            Vector3 offset = EnemyAnchorUtility.GetOffset(enemy, _anchor, _extraHeight);
            FlipbookSprite sprite = _pool.Get();
            sprite.Play(Vector3.zero, 1f, _look.Tint, true, float.PositiveInfinity, enemy.transform, offset);
            _active[enemy] = sprite;
        }

        private void OnCurseRemoved(Component enemy)
        {
            if (enemy != null && _active.TryGetValue(enemy, out FlipbookSprite sprite))
            {
                // Stop() hands the sprite back to the pool, which removes it from _active.
                sprite.Stop();
            }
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
