namespace Roguelike.Enemies
{
    /// <summary>
    /// An enemy behaviour that can wait in place until the player arrives (ADR 0004: enemies spawn asleep and wake
    /// when the player enters their room). The spawner calls these, so it works with any enemy type.
    /// </summary>
    public interface IWakeable
    {
        void Sleep();
        void Wake();
    }
}
