using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Base class for item behaviors. Each effect is an asset that only holds tuning numbers;
    /// it keeps no state of its own, because one asset is shared by every copy of the item.
    /// The current stack count is always passed in.
    ///
    /// Effects only run when something happens (a pickup or an arrow hit). Nothing here runs every frame,
    /// so holding lots of items costs nothing between shots.
    /// </summary>
    public abstract class AttachmentEffect : ScriptableObject
    {
        /// <summary>
        /// Called whenever the inventory changes. Add this item's bonus to the crossbow's modifiers here.
        /// The modifiers were already reset, so just add for the current stack count.
        /// </summary>
        public virtual void Apply(AttachmentInventory inventory, int stacks)
        {
        }

        /// <summary>
        /// Called once for every enemy an arrow hits.
        /// </summary>
        public virtual void OnArrowHit(AttachmentInventory inventory, in ArrowHit hit, int stacks)
        {
        }

        /// <summary>
        /// Called once for every enemy a cannonball hits: the enemy it hit directly AND every enemy in the blast.
        /// Only runs for items whose Weapon setting includes the cannon. Cannon hits never add stuck bolts.
        /// </summary>
        public virtual void OnCannonHit(AttachmentInventory inventory, in CannonHit hit, int stacks)
        {
        }

        /// <summary>
        /// Called when a cannon blast knocks stuck bolts out of an enemy (dislodge, built into the cannon).
        /// Runs right after OnCannonHit for that enemy, only for items whose Weapon setting includes the cannon.
        /// Bolts = how many were knocked out (always 1 or more).
        /// </summary>
        public virtual void OnBoltsDislodged(AttachmentInventory inventory, in CannonHit hit, int bolts, int stacks)
        {
        }

        /// <summary>
        /// Called once per cannon blast, even if it hit no enemies (for things like a fire patch on the floor).
        /// Runs after every enemy in the blast was handled. Only for items whose Weapon setting includes the cannon.
        /// </summary>
        public virtual void OnCannonBlast(AttachmentInventory inventory, Vector3 center, float radius, int stacks)
        {
        }

        /// <summary>
        /// Return true when more copies would do nothing, so the item leaves the drop pool
        /// (for example, Rabbit's foot at 100% crit chance).
        /// </summary>
        public virtual bool IsMaxedOut(AttachmentInventory inventory, int stacks)
        {
            return false;
        }

        /// <summary>
        /// Helper for "+X per pickup" numbers: the first copy gives the base value, each extra copy adds perExtraStack.
        /// </summary>
        protected static float Scaled(float baseValue, float perExtraStack, int stacks)
        {
            return baseValue + perExtraStack * Mathf.Max(0, stacks - 1);
        }
    }
}
