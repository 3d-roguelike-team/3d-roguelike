using System.Collections.Generic;
using NUnit.Framework;
using Roguelike.Core;
using Roguelike.Player;

namespace Roguelike.Tests.EditMode
{
    public class DamageBlockersTests
    {
        // Blocks while it has charges, and counts how often it was asked.
        private sealed class FakeBlocker : IDamageBlocker
        {
            public int Charges;
            public int TimesAsked;

            public FakeBlocker(int charges)
            {
                Charges = charges;
            }

            public bool TryBlock(float amount)
            {
                TimesAsked++;
                if (Charges <= 0)
                {
                    return false;
                }

                Charges--;
                return true;
            }
        }

        [Test]
        public void TryBlock_NoBlockers_ReturnsFalse()
        {
            Assert.IsFalse(DamageBlockers.TryBlock(new List<IDamageBlocker>(), 10f));
        }

        [Test]
        public void TryBlock_BlockerWithCharge_BlocksAndUsesOneCharge()
        {
            var shield = new FakeBlocker(2);

            bool blocked = DamageBlockers.TryBlock(new List<IDamageBlocker> { shield }, 10f);

            Assert.IsTrue(blocked);
            Assert.AreEqual(1, shield.Charges);
        }

        [Test]
        public void TryBlock_BlockerOutOfCharges_DoesNotBlock()
        {
            var shield = new FakeBlocker(0);

            Assert.IsFalse(DamageBlockers.TryBlock(new List<IDamageBlocker> { shield }, 10f));
        }

        [Test]
        public void TryBlock_FirstBlockerWins_SecondIsNotAsked()
        {
            var first = new FakeBlocker(1);
            var second = new FakeBlocker(1);

            bool blocked = DamageBlockers.TryBlock(new List<IDamageBlocker> { first, second }, 10f);

            Assert.IsTrue(blocked);
            Assert.AreEqual(0, first.Charges);
            Assert.AreEqual(1, second.Charges);
            Assert.AreEqual(0, second.TimesAsked);
        }

        [Test]
        public void TryBlock_EmptyBlockerFirst_FallsThroughToNext()
        {
            var empty = new FakeBlocker(0);
            var shield = new FakeBlocker(1);

            bool blocked = DamageBlockers.TryBlock(new List<IDamageBlocker> { empty, shield }, 10f);

            Assert.IsTrue(blocked);
            Assert.AreEqual(0, shield.Charges);
        }
    }
}
