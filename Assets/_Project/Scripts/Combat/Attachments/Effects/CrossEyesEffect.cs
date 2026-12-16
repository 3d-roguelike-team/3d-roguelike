using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Cross eyes ring. Gives ALL damage (arrows, lightning, explosions, poison) a separate chance to crit for 2x.
    /// If an arrow crits normally AND this procs on the same hit, the crossbow's crit damage is doubled.
    /// Kept very low on purpose: the defaults reach 10% at 3 copies.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_CrossEyes", menuName = "Roguelike/Combat/Effects/Cross Eyes Crit")]
    public class CrossEyesEffect : AttachmentEffect
    {
        // Chance per copy, from 0 to 1. 0.0333 x 3 copies = about 10%.
        [SerializeField] private float _chancePerStack = 0.0333f;

        public override void Apply(AttachmentInventory inventory, int stacks)
        {
            CrossbowModifiers modifiers = inventory.Crossbow.Modifiers;
            modifiers.CrossEyesChance = Mathf.Min(1f, modifiers.CrossEyesChance + _chancePerStack * stacks);
        }

        public override bool IsMaxedOut(AttachmentInventory inventory, int stacks)
        {
            return inventory.Crossbow.Modifiers.CrossEyesChance >= 1f;
        }
    }
}
