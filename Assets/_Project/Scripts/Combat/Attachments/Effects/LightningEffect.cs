using System.Collections.Generic;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Lightning bolt. Each arrow hit has a chance to strike the enemy with lightning.
    /// After each strike, the same chance is rolled again to jump to a RANDOM enemy that hasn't been hit yet,
    /// within Jump Radius of the enemy that was just struck (so the path wanders a bit differently each time).
    /// Every enemy it jumps to must also stay within Max Distance From First Target, so it can't crawl across the room.
    /// It keeps jumping until a roll misses or it reaches the max number of jumps.
    ///
    /// Stacking (defaults): chance is +10% per copy (10%, 20%, 30%...), used for the first strike AND every jump.
    /// Damage is 7.5 with one copy, +5 per extra copy. Max jumps goes up by 1 for every 2 copies.
    ///
    /// Performance: each jump is one small "enemies nearby?" check with a reused buffer, and the max
    /// jumps keep it bounded, so rolling every jump is cheap.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_Lightning", menuName = "Roguelike/Combat/Effects/Lightning")]
    public class LightningEffect : AttachmentEffect
    {
        [Header("Chance (0 to 1)")]
        // Chance for an arrow to call lightning, and also the chance for each jump. Capped at 1 (100%).
        [SerializeField] private float _baseChance = 0.1f;
        [SerializeField] private float _chancePerExtraStack = 0.1f;

        [Header("Chaining")]
        [Min(0)] [SerializeField] private int _baseMaxJumps = 1;
        // The max jumps goes up by 1 every this many copies.
        [Min(1)] [SerializeField] private int _copiesPerExtraJump = 2;
        // How far one jump can reach, measured from the enemy that was just struck.
        [SerializeField] private float _jumpRadius = 8f;
        // Hard limit: no enemy farther than this from the enemy the arrow hit can be struck, however many jumps.
        [SerializeField] private float _maxDistanceFromFirstTarget = 16f;

        [Header("Damage (per strike, the same for every jump)")]
        [SerializeField] private float _baseDamage = 7.5f;
        [SerializeField] private float _damagePerExtraStack = 5f;

        [Header("Targets")]
        // Set this to the Enemy layer.
        [SerializeField] private LayerMask _enemyMask;

        // Reused every strike so lightning never allocates memory.
        private static readonly Collider[] OverlapBuffer = new Collider[32];
        private static readonly HashSet<IDamageable> AlreadyStruck = new HashSet<IDamageable>();

        public override void OnArrowHit(AttachmentInventory inventory, in ArrowHit hit, int stacks)
        {
            float chance = Mathf.Min(1f, Scaled(_baseChance, _chancePerExtraStack, stacks));
            if (Random.value >= chance)
            {
                return;
            }

            int maxJumps = _baseMaxJumps + stacks / _copiesPerExtraJump;
            float damage = Scaled(_baseDamage, _damagePerExtraStack, stacks);

            AlreadyStruck.Clear();
            IDamageable current = hit.Target;
            Vector3 currentPosition = hit.TargetComponent.transform.position;
            Vector3 firstPosition = currentPosition;

            // First strike on the enemy the arrow hit.
            AlreadyStruck.Add(current);
            CombatEffectEvents.RaiseLightningStruck(currentPosition);
            inventory.DealItemDamage(current, damage, currentPosition, true, DamageSource.Lightning);

            for (int jump = 0; jump < maxJumps; jump++)
            {
                // Each jump has to win the same roll again.
                if (Random.value >= chance)
                {
                    break;
                }

                if (!TryPickRandomUnstruck(currentPosition, firstPosition, out IDamageable next, out Vector3 nextPosition))
                {
                    break;
                }

                // Visuals listen for this (see the EffectVisuals folder).
                CombatEffectEvents.RaiseLightningJumped(currentPosition, nextPosition);

                AlreadyStruck.Add(next);
                inventory.DealItemDamage(next, damage, nextPosition, true, DamageSource.Lightning);
                current = next;
                currentPosition = nextPosition;
            }
        }

        // Picks a random enemy near "from" that hasn't been struck yet and is still within the hard limit
        // around the first target. Every valid enemy has an equal chance, picked in one pass over the
        // nearby list with no extra memory (count the valid ones; the Nth valid one replaces the pick 1-in-N times).
        private bool TryPickRandomUnstruck(Vector3 from, Vector3 firstPosition, out IDamageable picked,
            out Vector3 pickedPosition)
        {
            picked = null;
            pickedPosition = from;
            int validCount = 0;
            float maxFromFirstSqr = _maxDistanceFromFirstTarget * _maxDistanceFromFirstTarget;

            int count = Physics.OverlapSphereNonAlloc(from, _jumpRadius, OverlapBuffer, _enemyMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                IDamageable candidate = OverlapBuffer[i].GetComponentInParent<IDamageable>();
                if (candidate == null || candidate.IsDead || AlreadyStruck.Contains(candidate))
                {
                    continue;
                }

                Vector3 position = ((Component)candidate).transform.position;
                if ((position - firstPosition).sqrMagnitude > maxFromFirstSqr)
                {
                    continue;
                }

                validCount++;
                if (Random.Range(0, validCount) == 0)
                {
                    picked = candidate;
                    pickedPosition = position;
                }
            }

            return picked != null;
        }
    }
}
