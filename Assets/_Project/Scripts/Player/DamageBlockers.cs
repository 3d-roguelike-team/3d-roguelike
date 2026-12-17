using System.Collections.Generic;
using Roguelike.Core;

namespace Roguelike.Player
{
    /// <summary>
    /// Asks a list of <see cref="IDamageBlocker"/>s whether a hit is absorbed. Pure C#, so it can be unit-tested.
    /// </summary>
    public static class DamageBlockers
    {
        /// <summary>
        /// True if any blocker absorbs the hit. Blockers are asked in order and the first that blocks wins,
        /// so one hit uses up at most one charge.
        /// </summary>
        public static bool TryBlock(IReadOnlyList<IDamageBlocker> blockers, float amount)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                if (blockers[i] != null && blockers[i].TryBlock(amount))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
