using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Metal limbs. Each copy adds a flat amount to the crit multiplier, with no cap.
    /// Example with the defaults: base 2x, one copy 2.25x, four copies 3x.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_CritDamage", menuName = "Roguelike/Combat/Effects/Crit Damage (Metal Limbs)")]
    public class CritDamageEffect : AttachmentEffect
    {
        // Added to the crit multiplier per copy. 0.25 = crits deal +25% of base damage more.
        [SerializeField] private float _bonusMultiplierPerStack = 0.25f;

        public override void Apply(AttachmentInventory inventory, int stacks)
        {
            inventory.Crossbow.Modifiers.BonusCritMultiplier += _bonusMultiplierPerStack * stacks;
        }
    }
}
