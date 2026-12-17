using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Barbed tips (cannon item). When a cannon blast knocks stuck bolts out of an enemy (dislodge), the enemy
    /// takes damage for every bolt that came out. Damage per bolt is a fraction of the crossbow's CURRENT arrow
    /// damage, so it keeps up with arrow-damage upgrades.
    /// Defaults: 1/3 of an arrow per bolt with one copy, +1/4 of an arrow per extra copy.
    /// All bolts from one blast land as one hit (one damage number). Cross eyes ring can crit it.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_BarbedTips", menuName = "Roguelike/Combat/Cannon Effects/Barbed Tips")]
    public class BarbedTipsEffect : AttachmentEffect
    {
        [Header("Damage per dislodged bolt (fraction of the crossbow's arrow damage)")]
        [Min(0f)] [SerializeField] private float _fractionAtOneCopy = 1f / 3f;
        [Min(0f)] [SerializeField] private float _fractionPerExtraCopy = 0.25f;

        public override void OnBoltsDislodged(AttachmentInventory inventory, in CannonHit hit, int bolts, int stacks)
        {
            if (hit.Target.IsDead || inventory.Crossbow == null)
            {
                return;
            }

            float arrowDamage = inventory.Crossbow.Stats.Get(StatType.Damage);
            float perBolt = arrowDamage * Scaled(_fractionAtOneCopy, _fractionPerExtraCopy, stacks);
            inventory.DealItemDamage(hit.Target, perBolt * bolts, hit.TargetComponent.transform.position, true,
                DamageSource.Barbed);
        }
    }
}
