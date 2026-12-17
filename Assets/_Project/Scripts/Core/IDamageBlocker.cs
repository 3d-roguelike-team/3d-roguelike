namespace Roguelike.Core
{
    /// <summary>
    /// Something that can absorb a hit before it reaches health, such as a shield item. Put it on the
    /// damageable's GameObject (or a child). It tracks its own charges; the damageable only asks per hit.
    /// </summary>
    public interface IDamageBlocker
    {
        /// <summary>Returns true if this hit is fully absorbed, using up a charge if it has them.</summary>
        bool TryBlock(float amount);
    }
}
