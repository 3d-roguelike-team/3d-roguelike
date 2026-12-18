using NUnit.Framework;
using Roguelike.Enemies.Mangler;

namespace Roguelike.Tests.EditMode
{
    public class ManglerBrainTests
    {
        private const float VolleyRange = 45f;
        private const float RingChance = 0.35f;

        private static ManglerState Choose(
            float distance = 20f,
            bool lineOfSight = true,
            bool attackReady = true,
            bool phaseTwo = false,
            float ringRoll = 0.9f)
        {
            return ManglerBrain.ChooseState(distance, VolleyRange, lineOfSight, attackReady, phaseTwo, ringRoll, RingChance);
        }

        [Test]
        public void AttackOnCooldown_KeepsMoving()
        {
            Assert.AreEqual(ManglerState.Moving, Choose(attackReady: false));
            Assert.AreEqual(ManglerState.Moving, Choose(attackReady: false, phaseTwo: true, ringRoll: 0f));
        }

        [Test]
        public void PhaseOne_InRangeWithSight_FiresVolley()
        {
            Assert.AreEqual(ManglerState.Volley, Choose());
            Assert.AreEqual(ManglerState.Volley, Choose(distance: VolleyRange));
        }

        [Test]
        public void PhaseOne_NeverRings_EvenOnALowRoll()
        {
            Assert.AreEqual(ManglerState.Volley, Choose(ringRoll: 0f));
        }

        [Test]
        public void PhaseOne_NoSightOrOutOfRange_KeepsMoving()
        {
            Assert.AreEqual(ManglerState.Moving, Choose(lineOfSight: false));
            Assert.AreEqual(ManglerState.Moving, Choose(distance: VolleyRange + 1f));
        }

        [Test]
        public void PhaseTwo_LowRoll_Rings()
        {
            Assert.AreEqual(ManglerState.Ring, Choose(phaseTwo: true, ringRoll: 0.1f));
        }

        [Test]
        public void PhaseTwo_HighRollWithSight_FiresVolley()
        {
            Assert.AreEqual(ManglerState.Volley, Choose(phaseTwo: true, ringRoll: 0.9f));
        }

        [Test]
        public void PhaseTwo_PlayerHidden_RingsToFlushThemOut()
        {
            Assert.AreEqual(ManglerState.Ring, Choose(phaseTwo: true, lineOfSight: false, ringRoll: 0.9f));
        }

        [Test]
        public void IsPhaseTwo_AtOrBelowThreshold()
        {
            Assert.IsFalse(ManglerBrain.IsPhaseTwo(51f, 100f, 0.5f));
            Assert.IsTrue(ManglerBrain.IsPhaseTwo(50f, 100f, 0.5f));
            Assert.IsTrue(ManglerBrain.IsPhaseTwo(10f, 100f, 0.5f));
        }

        [Test]
        public void IsPhaseTwo_ZeroMaxHealth_IsFalse()
        {
            Assert.IsFalse(ManglerBrain.IsPhaseTwo(0f, 0f, 0.5f));
        }

        [Test]
        public void Shield_OnlyWhileMoving()
        {
            Assert.AreEqual(0.5f, ManglerBrain.IncomingDamageMultiplier(ManglerState.Moving, 0.5f));
            Assert.AreEqual(1f, ManglerBrain.IncomingDamageMultiplier(ManglerState.Volley, 0.5f));
            Assert.AreEqual(1f, ManglerBrain.IncomingDamageMultiplier(ManglerState.Ring, 0.5f));
            Assert.AreEqual(1f, ManglerBrain.IncomingDamageMultiplier(ManglerState.Idle, 0.5f));
        }

        [Test]
        public void FanAngle_SpreadsEvenlyAndSymmetrically()
        {
            Assert.AreEqual(-15f, ManglerBrain.FanAngle(0, 3, 30f), 0.0001f);
            Assert.AreEqual(0f, ManglerBrain.FanAngle(1, 3, 30f), 0.0001f);
            Assert.AreEqual(15f, ManglerBrain.FanAngle(2, 3, 30f), 0.0001f);
            Assert.AreEqual(-7.5f, ManglerBrain.FanAngle(1, 5, 30f), 0.0001f);
        }

        [Test]
        public void FanAngle_SingleOrb_FliesStraight()
        {
            Assert.AreEqual(0f, ManglerBrain.FanAngle(0, 1, 30f));
        }

        [Test]
        public void RingAngle_CoversFullCircleWithoutDoubling()
        {
            Assert.AreEqual(0f, ManglerBrain.RingAngle(0, 16), 0.0001f);
            Assert.AreEqual(90f, ManglerBrain.RingAngle(4, 16), 0.0001f);
            Assert.AreEqual(337.5f, ManglerBrain.RingAngle(15, 16), 0.0001f);
        }
    }
}
