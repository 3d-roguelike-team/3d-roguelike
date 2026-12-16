using NUnit.Framework;
using Roguelike.Level;

namespace Roguelike.Tests.EditMode
{
    public class StagePlanTests
    {
        private const int CombatRooms = 4;

        [TestCase(0, RoomType.Combat)]
        [TestCase(1, RoomType.Combat)]
        [TestCase(4, RoomType.Combat)]
        [TestCase(5, RoomType.Boss)]
        [TestCase(6, RoomType.Shop)]
        [TestCase(7, RoomType.Combat)]
        [TestCase(11, RoomType.Boss)]
        [TestCase(12, RoomType.Shop)]
        [TestCase(13, RoomType.Combat)]
        public void KindAt_FollowsFourCombatThenBossThenShop(int depth, RoomType expected)
        {
            Assert.AreEqual(expected, StagePlan.KindAt(depth, CombatRooms));
        }

        [TestCase(0, 0)]
        [TestCase(6, 0)]
        [TestCase(7, 1)]
        [TestCase(12, 1)]
        [TestCase(13, 2)]
        public void StageAt_CountsFromZero(int depth, int expected)
        {
            Assert.AreEqual(expected, StagePlan.StageAt(depth, CombatRooms));
        }

        [TestCase(1, false)]
        [TestCase(6, false)]
        [TestCase(7, true)]
        [TestCase(13, true)]
        [TestCase(14, false)]
        public void StartsStage_OnlyRightAfterAShop(int depth, bool expected)
        {
            Assert.AreEqual(expected, StagePlan.StartsStage(depth, CombatRooms));
        }
    }
}
