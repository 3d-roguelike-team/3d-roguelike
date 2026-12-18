using NUnit.Framework;
using Roguelike.Enemies.Spawning;

namespace Roguelike.Tests.EditMode
{
    public class SpawnPlannerTests
    {
        [Test]
        public void EnemyCount_AtDifficultyOne_StaysWithinMinMax()
        {
            var random = new System.Random(123);
            for (int i = 0; i < 200; i++)
            {
                int count = SpawnPlanner.EnemyCount(3, 6, 1f, 1f, 16, random);
                Assert.That(count, Is.InRange(3, 6));
            }
        }

        [Test]
        public void EnemyCount_AddsExtraPerDifficultyPointAboveOne()
        {
            int atOne = SpawnPlanner.EnemyCount(4, 4, 1f, 1f, 16, new System.Random(1));
            int atThree = SpawnPlanner.EnemyCount(4, 4, 1f, 3f, 16, new System.Random(1));

            Assert.AreEqual(4, atOne);
            Assert.AreEqual(6, atThree);
        }

        [Test]
        public void EnemyCount_NeverExceedsAvailableSpots()
        {
            Assert.AreEqual(2, SpawnPlanner.EnemyCount(5, 8, 2f, 10f, 2, new System.Random(1)));
            Assert.AreEqual(0, SpawnPlanner.EnemyCount(5, 8, 2f, 10f, 0, new System.Random(1)));
        }

        [Test]
        public void EnemyCount_SameSeed_SameResult()
        {
            int a = SpawnPlanner.EnemyCount(1, 10, 0f, 1f, 16, new System.Random(42));
            int b = SpawnPlanner.EnemyCount(1, 10, 0f, 1f, 16, new System.Random(42));
            Assert.AreEqual(a, b);
        }

        [Test]
        public void PickEntry_UsesWeights()
        {
            var light = new EnemySpawnEntry(null, 1f, 0f);
            var heavy = new EnemySpawnEntry(null, 3f, 0f);
            var entries = new[] { light, heavy };

            // Total weight 4: rolls below 0.25 land on the first entry, the rest on the second.
            Assert.AreSame(light, SpawnPlanner.PickEntry(entries, 1f, 0.1));
            Assert.AreSame(heavy, SpawnPlanner.PickEntry(entries, 1f, 0.3));
            Assert.AreSame(heavy, SpawnPlanner.PickEntry(entries, 1f, 0.999));
        }

        [Test]
        public void PickEntry_SkipsEntriesAboveCurrentDifficulty()
        {
            var fodder = new EnemySpawnEntry(null, 1f, 0f);
            var elite = new EnemySpawnEntry(null, 100f, 3f);
            var entries = new[] { fodder, elite };

            Assert.AreSame(fodder, SpawnPlanner.PickEntry(entries, 1f, 0.9));
            Assert.AreSame(elite, SpawnPlanner.PickEntry(entries, 3f, 0.9));
        }

        [Test]
        public void PickEntry_NothingAllowed_ReturnsNull()
        {
            var entries = new[] { new EnemySpawnEntry(null, 0f, 0f), new EnemySpawnEntry(null, 1f, 5f) };
            Assert.IsNull(SpawnPlanner.PickEntry(entries, 1f, 0.5));
            Assert.IsNull(SpawnPlanner.PickEntry(new EnemySpawnEntry[0], 1f, 0.5));
        }

        [Test]
        public void StatMultiplier_IsOneAtStartAndGrowsPerPoint()
        {
            Assert.AreEqual(1f, SpawnPlanner.StatMultiplier(0.25f, 1f), 0.0001f);
            Assert.AreEqual(1.5f, SpawnPlanner.StatMultiplier(0.25f, 3f), 0.0001f);
            Assert.AreEqual(1f, SpawnPlanner.StatMultiplier(0.25f, 0.5f), 0.0001f);
        }
    }
}
