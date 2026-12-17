using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Rabbit's foot. The crit chance itself comes from the item's stat modifier
    /// (CritChance, Flat, e.g. 0.05 = +5% per copy). This effect only takes the item out of
    /// the drop pool once crit chance reaches 100%, since more copies would do nothing.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_CritChanceCap", menuName = "Roguelike/Combat/Effects/Crit Chance Cap (Rabbit's Foot)")]
    public class CritChanceCapEffect : AttachmentEffect
    {
        public override bool IsMaxedOut(AttachmentInventory inventory, int stacks)
        {
            return inventory.Crossbow.Stats.Get(StatType.CritChance) >= 1f;
        }
    }
}
