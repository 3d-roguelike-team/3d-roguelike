using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// Reuses FlipbookSprites so effects never create or destroy objects during a fight.
    /// </summary>
    public class SpriteEffectPool
    {
        private readonly Transform _parent;
        private readonly SpriteEffectLook _look;
        private readonly Stack<FlipbookSprite> _free = new Stack<FlipbookSprite>();
        private readonly System.Action<FlipbookSprite> _onFinished;

        public SpriteEffectPool(Transform parent, SpriteEffectLook look, System.Action<FlipbookSprite> onFinished = null)
        {
            _parent = parent;
            _look = look;
            _onFinished = onFinished;
        }

        public SpriteEffectLook Look => _look;

        /// <summary>True when there's nothing to show (no frames and no prefab), so callers can skip.</summary>
        public bool IsEmpty => _look == null || (_look.PrefabOverride == null && !_look.HasFrames);

        public FlipbookSprite Get()
        {
            FlipbookSprite sprite = _free.Count > 0
                ? _free.Pop()
                : FlipbookSprite.Create(_parent, _look, Return);
            return sprite;
        }

        private void Return(FlipbookSprite sprite)
        {
            _free.Push(sprite);
            _onFinished?.Invoke(sprite);
        }
    }

    /// <summary>
    /// Where on an enemy to put an effect, worked out from its collider so it fits any enemy size.
    /// </summary>
    public enum EnemyAnchor
    {
        Feet,
        Center,
        AboveHead,
    }

    public static class EnemyAnchorUtility
    {
        /// <summary>Offset from the enemy's transform position to the anchor point.</summary>
        public static Vector3 GetOffset(Component enemy, EnemyAnchor anchor, float extraHeight)
        {
            Vector3 origin = enemy.transform.position;
            Collider collider = enemy.GetComponentInChildren<Collider>();
            if (collider == null || anchor == EnemyAnchor.Feet)
            {
                return Vector3.up * extraHeight;
            }

            Bounds bounds = collider.bounds;
            float y = anchor == EnemyAnchor.Center ? bounds.center.y : bounds.max.y;
            Vector3 point = new Vector3(bounds.center.x, y, bounds.center.z);
            return point - origin + Vector3.up * extraHeight;
        }
    }
}
