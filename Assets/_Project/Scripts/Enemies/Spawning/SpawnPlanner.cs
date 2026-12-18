using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Enemies.Spawning
{
    /// <summary>
    /// The spawner's numbers, kept free of scene objects so they can be tested in EditMode.
    /// Difficulty starts at 1; only the part above 1 adds enemies or stats.
    /// </summary>
    public static class SpawnPlanner
    {
        public static float DifficultyBonus(float difficulty)
        {
            return Mathf.Max(0f, difficulty - 1f);
        }

        /// <summary>A random count in [min, max], plus the difficulty extra, never more than there are spots.</summary>
        public static int EnemyCount(int min, int max, float extraPerDifficulty, float difficulty, int availableSpots, System.Random random)
        {
            int low = Mathf.Max(0, Mathf.Min(min, max));
            int high = Mathf.Max(low, max);
            int count = random.Next(low, high + 1) + Mathf.FloorToInt(DifficultyBonus(difficulty) * extraPerDifficulty);
            return Mathf.Clamp(count, 0, Mathf.Max(0, availableSpots));
        }

        /// <summary>
        /// Picks an entry by weight among those allowed at <paramref name="difficulty"/>.
        /// <paramref name="roll"/> is in [0, 1). Returns null when nothing is allowed.
        /// </summary>
        public static EnemySpawnEntry PickEntry(IReadOnlyList<EnemySpawnEntry> entries, float difficulty, double roll)
        {
            float total = 0f;
            EnemySpawnEntry lastAllowed = null;

            for (int i = 0; i < entries.Count; i++)
            {
                if (IsAllowed(entries[i], difficulty))
                {
                    total += entries[i].Weight;
                    lastAllowed = entries[i];
                }
            }

            if (total <= 0f)
            {
                return null;
            }

            float target = (float)roll * total;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!IsAllowed(entries[i], difficulty))
                {
                    continue;
                }

                target -= entries[i].Weight;
                if (target < 0f)
                {
                    return entries[i];
                }
            }

            // Float rounding can leave a sliver at the very top of the range.
            return lastAllowed;
        }

        /// <summary>The multiplier for one stat: 1 at difficulty 1, rising by <paramref name="perDifficulty"/> per point.</summary>
        public static float StatMultiplier(float perDifficulty, float difficulty)
        {
            return 1f + DifficultyBonus(difficulty) * perDifficulty;
        }

        private static bool IsAllowed(EnemySpawnEntry entry, float difficulty)
        {
            return entry != null && entry.Weight > 0f && difficulty >= entry.MinDifficulty;
        }
    }
}
