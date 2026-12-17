using Roguelike.Combat.Attachments;
using UnityEngine;

namespace Roguelike.Combat.EffectVisuals
{
    /// <summary>
    /// A quick spark above the enemy's head (next to its health bar) whenever it takes a crit:
    /// arrow crits, and item damage (lightning, poison, explosions) crit by Cross eyes ring.
    /// A double crit (normal crit + Cross eyes on the same arrow) is bigger and uses its own tint.
    /// Swap the art in the Inspector (Look), or delete this component to remove the visual.
    /// </summary>
    public class CritVisual : MonoBehaviour
    {
        [SerializeField] private SpriteEffectLook _look = new SpriteEffectLook { WorldSize = 0.6f, FramesPerSecond = 18f };

        [Header("Where")]
        [Tooltip("On: show it at the enemy's health bar (its world-space Canvas), falling back to the top of its collider. Off: at the exact hit point.")]
        [SerializeField] private bool _aboveHead = true;
        [Tooltip("How far above the health bar (or head) the spark sits, in Unity units.")]
        [SerializeField] private float _heightAboveHead = 0.35f;
        [Tooltip("Random sideways spread so several quick crits don't stack on one spot.")]
        [SerializeField] private float _sideJitter = 0.2f;

        [Header("Double crit")]
        [SerializeField] private float _doubleCritSize = 1.6f;
        [SerializeField] private Color _doubleCritTint = new Color(1f, 0.35f, 0.9f);

        private SpriteEffectPool _pool;

        private void Awake() => _pool = new SpriteEffectPool(transform, _look);
        private void OnEnable() => CombatEffectEvents.Crit += OnCrit;
        private void OnDisable() => CombatEffectEvents.Crit -= OnCrit;

        private void OnCrit(Component enemy, Vector3 point, bool isDouble)
        {
            if (_pool.IsEmpty)
            {
                return;
            }

            Vector3 position = point;
            if (_aboveHead && enemy != null)
            {
                position = GetHeadPosition(enemy) + Vector3.up * _heightAboveHead;
                Camera camera = Camera.main;
                if (camera != null && _sideJitter > 0f)
                {
                    position += camera.transform.right * Random.Range(-_sideJitter, _sideJitter);
                }
            }

            // Not stuck to the enemy: a crit that kills would otherwise vanish with it.
            _pool.Get().Play(position,
                isDouble ? _doubleCritSize : 1f,
                isDouble ? _doubleCritTint : _look.Tint,
                false, _look.OneShotDuration);
        }

        private static Vector3 GetHeadPosition(Component enemy)
        {
            // The enemy health bar is a world-space Canvas on the enemy. Using it keeps the spark
            // next to the bar without this code depending on the Enemies scripts.
            Canvas healthBar = enemy.GetComponentInChildren<Canvas>();
            if (healthBar != null)
            {
                return healthBar.transform.position;
            }

            return enemy.transform.position + EnemyAnchorUtility.GetOffset(enemy, EnemyAnchor.AboveHead, 0f);
        }
    }
}
