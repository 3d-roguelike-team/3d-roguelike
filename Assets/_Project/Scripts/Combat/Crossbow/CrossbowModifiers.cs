namespace Roguelike.Combat
{
    /// <summary>
    /// Crossbow bonuses that items grant but that aren't shared stats in Core's StatType list.
    /// Keeping them here means no Core change is needed for these items.
    ///
    /// The item inventory calls Reset() and then lets every held item add its bonus again
    /// whenever an item is picked up or removed. So these values are only rebuilt on pickup,
    /// never every frame.
    /// </summary>
    public class CrossbowModifiers
    {
        // How many extra enemies each arrow passes through (High caliber arrows). 0 = stops at the first enemy.
        public int ExtraPierce;

        // Added to the weapon's base crit multiplier (Metal limbs). Base 2.0 + 0.5 bonus = crits deal 2.5x.
        public float BonusCritMultiplier;

        // Chance (0 to 1) that ANY damage, including item damage, crits for 2x (Cross eyes ring).
        public float CrossEyesChance;

        public void Reset()
        {
            ExtraPierce = 0;
            BonusCritMultiplier = 0f;
            CrossEyesChance = 0f;
        }
    }
}
