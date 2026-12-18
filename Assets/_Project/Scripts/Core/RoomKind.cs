namespace Roguelike.Core
{
    /// <summary>
    /// What a room is for, as other modules see it (ADR 0004). Level keeps its own RoomType for generation and maps
    /// it to this when raising events.
    /// </summary>
    public enum RoomKind
    {
        Combat,
        Boss,
        Shop
    }
}
