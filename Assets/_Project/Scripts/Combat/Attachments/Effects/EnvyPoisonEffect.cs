using System.Collections.Generic;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Poison tipped (Envy). Arrows poison the enemy for a % of its MAX health per second.
    /// Poison can't kill: it stops at 1 health. Both the damage and how long it lasts grow per copy.
    /// Hitting a poisoned enemy again refreshes the timer.
    ///
    /// Using max health means the number is worked out once per hit, not recalculated every tick.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_EnvyPoison", menuName = "Roguelike/Combat/Effects/Envy Poison")]
    public class EnvyPoisonEffect : AttachmentEffect
    {
        [Header("Damage (fraction of max health per second)")]
        // 0.02 = 2% of max health per second with one copy (2 per second on a 100 health enemy).
        [SerializeField] private float _baseDamagePercent = 0.02f;
        [SerializeField] private float _damagePercentPerExtraStack = 0.01f;

        [Header("Duration (seconds)")]
        [SerializeField] private float _baseDuration = 4f;
        [SerializeField] private float _durationPerExtraStack = 1f;

        [Header("Cannon early trigger (item Weapon set to Both)")]
        // When a cannon hit lands on a POISONED enemy, the poison jumps to EVERY other enemy within this range.
        // How far the poison can jump from the enemy that was hit, as a multiple of the cannon's CURRENT blast radius.
        // 1.5 = one and a half times the blast radius, so it grows with blast-size upgrades.
        [Min(0f)] [SerializeField] private float _cannonSpreadRadiusMultiplier = 1.5f;
        // Layers searched for enemies to spread to. Everything except the Player layer (6) by default, so the poison
        // never jumps to you; set it to the Enemy layer once enemies use it.
        [SerializeField] private LayerMask _cannonSpreadMask = ~(1 << 6);

        // Reused between spreads so finding nearby enemies doesn't allocate. Big enough for a crowded room;
        // if there were ever more colliders in range than this, the extra ones would simply be skipped.
        private static readonly Collider[] OverlapBuffer = new Collider[128];
        private static readonly List<IDamageable> Candidates = new List<IDamageable>(32);

        /// <summary>
        /// Early trigger: a cannon hit on a poisoned enemy spreads the poison to every other enemy within range.
        /// Each one gets this item's normal poison (based on its own max health); already-poisoned ones are refreshed.
        /// The cannon never poisons the enemy it hits by itself.
        /// </summary>
        public override void OnCannonHit(AttachmentInventory inventory, in CannonHit hit, int stacks)
        {
            if (!hit.TargetComponent.TryGetComponent(out EnemyAfflictions source) || !source.IsPoisoned)
            {
                return;
            }

            if (inventory.Cannon == null)
            {
                return;
            }

            float spreadRadius = inventory.Cannon.SplashRadius * _cannonSpreadRadiusMultiplier;
            Vector3 center = hit.TargetComponent.transform.position;
            int count = Physics.OverlapSphereNonAlloc(center, spreadRadius, OverlapBuffer, _cannonSpreadMask,
                QueryTriggerInteraction.Ignore);

            Candidates.Clear();
            for (int i = 0; i < count; i++)
            {
                IDamageable candidate = OverlapBuffer[i].GetComponentInParent<IDamageable>();
                if (candidate != null && !candidate.IsDead && !ReferenceEquals(candidate, hit.Target) &&
                    !Candidates.Contains(candidate))
                {
                    Candidates.Add(candidate);
                }
            }

            float duration = Scaled(_baseDuration, _durationPerExtraStack, stacks);
            float percent = Scaled(_baseDamagePercent, _damagePercentPerExtraStack, stacks);
            for (int i = 0; i < Candidates.Count; i++)
            {
                var enemy = (Component)Candidates[i];
                EnemyAfflictions.GetOrAdd(enemy).ApplyPoison(inventory, Candidates[i].MaxHealth * percent, duration);
            }
        }

        public override void OnArrowHit(AttachmentInventory inventory, in ArrowHit hit, int stacks)
        {
            if (hit.Target.IsDead)
            {
                return;
            }

            float damagePerSecond = hit.Target.MaxHealth * Scaled(_baseDamagePercent, _damagePercentPerExtraStack, stacks);
            float duration = Scaled(_baseDuration, _durationPerExtraStack, stacks);

            EnemyAfflictions.GetOrAdd(hit.TargetComponent)
                .ApplyPoison(inventory, damagePerSecond, duration);
        }
    }
}
