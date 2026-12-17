using System.Collections.Generic;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Holy cross(bow) (Wrath). Arrows curse enemies, and cursed enemies explode when they die,
    /// damaging other enemies nearby. Explosions can kill, so a crowd of cursed enemies chain-reacts.
    /// Radius (defaults): 2 with one copy, +1 per copy up to 4 copies (5), then +0.5 per copy after that,
    /// never more than Radius Cap. Damage: 20 with one copy, +10 per extra copy.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_WrathCurse", menuName = "Roguelike/Combat/Effects/Wrath Curse")]
    public class WrathCurseEffect : AttachmentEffect
    {
        [Header("Explosion size (Unity units)")]
        // Radius with one copy.
        [SerializeField] private float _radiusAtOneCopy = 2f;
        // Added for each copy from the 2nd up to "Early Copies".
        [SerializeField] private float _radiusPerEarlyCopy = 1f;
        [Min(1)] [SerializeField] private int _earlyCopies = 4;
        // Added for each copy after that (smaller, so big stacks don't cover the whole room).
        [SerializeField] private float _radiusPerLateCopy = 0.5f;
        // Hard limit on the radius, however many copies.
        [SerializeField] private float _radiusCap = 8f;

        [Header("Explosion damage")]
        [SerializeField] private float _baseDamage = 20f;
        [SerializeField] private float _damagePerExtraStack = 10f;

        [Header("Targets")]
        // Set this to the Enemy layer so explosions never look at walls or the player.
        [SerializeField] private LayerMask _enemyMask;

        // Reused between explosions so finding nearby enemies doesn't allocate.
        private static readonly Collider[] OverlapBuffer = new Collider[32];

        public override void OnArrowHit(AttachmentInventory inventory, in ArrowHit hit, int stacks)
        {
            EnemyAfflictions.GetOrAdd(hit.TargetComponent)
                .ApplyWrath(inventory, this, stacks);
        }

        /// <summary>
        /// Early trigger (set this item's Weapon to Both): a cannon hit, direct or splash, makes a cursed enemy
        /// explode right away and removes its curse, so it won't explode again when it dies.
        /// The cannon itself never curses anything.
        /// </summary>
        public override void OnCannonHit(AttachmentInventory inventory, in CannonHit hit, int stacks)
        {
            if (hit.TargetComponent.TryGetComponent(out EnemyAfflictions afflictions))
            {
                afflictions.DetonateWrathNow();
            }
        }

        /// <summary>
        /// Called by EnemyAfflictions when a cursed enemy dies.
        /// </summary>
        public void Explode(AttachmentInventory inventory, Vector3 position, int stacks, IDamageable exploder)
        {
            float radius = RadiusFor(stacks);
            float damage = Scaled(_baseDamage, _damagePerExtraStack, stacks);

            int count = Physics.OverlapSphereNonAlloc(position, radius, OverlapBuffer, _enemyMask,
                QueryTriggerInteraction.Ignore);

            // Copy the targets out first. Damaging them can kill another cursed enemy, whose explosion
            // reuses OverlapBuffer. Explosions are rare, so this small list is fine.
            var victims = new List<IDamageable>(count);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = OverlapBuffer[i].GetComponentInParent<IDamageable>();
                if (target != null && !ReferenceEquals(target, exploder) && !target.IsDead && !victims.Contains(target))
                {
                    victims.Add(target);
                }
            }

            foreach (IDamageable target in victims)
            {
                inventory.DealItemDamage(target, damage, position, true, DamageSource.Explosion);
            }

            // Visuals listen for this (see the EffectVisuals folder).
            CombatEffectEvents.RaiseWrathExploded(position, radius);
        }

        // Example with the defaults: 1 copy = 2, 2 = 3, 3 = 4, 4 = 5, 5 = 5.5, 6 = 6 ... capped at 8 (10 copies).
        private float RadiusFor(int stacks)
        {
            int earlyExtra = Mathf.Clamp(stacks, 1, _earlyCopies) - 1;
            int lateExtra = Mathf.Max(0, stacks - _earlyCopies);
            float radius = _radiusAtOneCopy + earlyExtra * _radiusPerEarlyCopy + lateExtra * _radiusPerLateCopy;
            return Mathf.Min(radius, _radiusCap);
        }
    }
}
