namespace Roguelike.Level
{
    /// <summary>What a room is for. See DESIGN.md section 7.</summary>
    public enum RoomType
    {
        Combat,
        Shop,

        // Added after Shop on purpose: Unity saves enums as numbers, so new values go at the end.
        Boss,
    }
}
