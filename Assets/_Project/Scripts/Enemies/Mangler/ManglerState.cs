namespace Roguelike.Enemies.Mangler
{
    /// <summary>What the Mangler boss is doing. Drives its AI, its shield and its sprite animation.</summary>
    public enum ManglerState
    {
        Asleep,
        Idle,
        Moving,
        Volley,
        Ring,
        Dead
    }
}
