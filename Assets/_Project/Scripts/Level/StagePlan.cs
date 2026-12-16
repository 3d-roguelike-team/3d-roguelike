namespace Roguelike.Level
{
    /// <summary>
    /// What kind of room goes at each depth (ADR 0004). Depth 0 is the start room; after it every stage is
    /// <c>combatRooms</c> combat rooms, then a boss room, then a shop, repeating forever.
    /// </summary>
    public static class StagePlan
    {
        /// <summary>The room type at <paramref name="depth"/>.</summary>
        public static RoomType KindAt(int depth, int combatRooms)
        {
            if (depth <= 0)
            {
                return RoomType.Combat;
            }

            int place = (depth - 1) % (combatRooms + 2);
            if (place < combatRooms)
            {
                return RoomType.Combat;
            }

            return place == combatRooms ? RoomType.Boss : RoomType.Shop;
        }

        /// <summary>Which stage <paramref name="depth"/> belongs to, counting from 0. The start room is in stage 0.</summary>
        public static int StageAt(int depth, int combatRooms)
        {
            return depth <= 0 ? 0 : (depth - 1) / (combatRooms + 2);
        }

        /// <summary>True for the first room of a stage after the first (the room right after a shop).</summary>
        public static bool StartsStage(int depth, int combatRooms)
        {
            return depth > 1 && (depth - 1) % (combatRooms + 2) == 0;
        }
    }
}
