namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Which weapon an item works with. Set per item on its Attachment Definition asset.
    ///   Crossbow: its stats change the crossbow, and its effects run on arrow hits (every item made so far).
    ///   Cannon:   its stats change the cannon, and its effects run on cannonball hits.
    ///   Both:     both of the above. The sins use this so a cannon hit can trigger them early.
    /// </summary>
    public enum ItemWeapon
    {
        Crossbow,
        Cannon,
        Both,
    }

    public static class ItemWeaponExtensions
    {
        public static bool IncludesCrossbow(this ItemWeapon weapon) => weapon != ItemWeapon.Cannon;
        public static bool IncludesCannon(this ItemWeapon weapon) => weapon != ItemWeapon.Crossbow;
    }
}
