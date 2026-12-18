using NUnit.Framework;
using Roguelike.Enemies.Fodder;

namespace Roguelike.Tests.EditMode
{
    public class FodderBrainTests
    {
        private const float MeleeRange = 2f;
        private const float RangedRange = 25f;

        private static FodderState Choose(float distance, bool lineOfSight = true, bool meleeReady = true, bool rangedReady = true)
        {
            return FodderBrain.ChooseState(distance, MeleeRange, RangedRange, lineOfSight, meleeReady, rangedReady);
        }

        [Test]
        public void WithinMeleeRange_MeleeReady_Grabs()
        {
            Assert.AreEqual(FodderState.MeleeAttack, Choose(1.5f));
            Assert.AreEqual(FodderState.MeleeAttack, Choose(MeleeRange));
        }

        [Test]
        public void WithinMeleeRange_MeleeOnCooldown_HoldsStillInsteadOfShooting()
        {
            Assert.AreEqual(FodderState.Idle, Choose(1.5f, meleeReady: false));
        }

        [Test]
        public void RangedBand_WithSightAndShotReady_Shoots()
        {
            Assert.AreEqual(FodderState.RangedAttack, Choose(10f));
            Assert.AreEqual(FodderState.RangedAttack, Choose(RangedRange));
        }

        [Test]
        public void RangedBand_NoSightOrShotOnCooldown_ClosesIn()
        {
            Assert.AreEqual(FodderState.Moving, Choose(10f, lineOfSight: false));
            Assert.AreEqual(FodderState.Moving, Choose(10f, rangedReady: false));
        }

        [Test]
        public void BeyondRangedRange_ClosesIn()
        {
            Assert.AreEqual(FodderState.Moving, Choose(RangedRange + 0.1f));
        }

        [TestCase(FodderState.Moving, 0.5f)]
        [TestCase(FodderState.MeleeAttack, 1f)]
        [TestCase(FodderState.RangedAttack, 1f)]
        [TestCase(FodderState.Idle, 1f)]
        [TestCase(FodderState.Asleep, 1f)]
        public void Shield_OnlyReducesDamageWhileMoving(FodderState state, float expected)
        {
            Assert.AreEqual(expected, FodderBrain.IncomingDamageMultiplier(state, 0.5f), 0.0001f);
        }
    }
}
