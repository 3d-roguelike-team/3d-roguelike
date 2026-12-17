using NUnit.Framework;
using Roguelike.Core;
using Roguelike.Player;

namespace Roguelike.Tests.EditMode
{
    public class HealthPoolTests
    {
        private static StatBlock StatsWithMaxHealth(float maxHealth)
        {
            var stats = new StatBlock();
            stats.SetBase(StatType.MaxHealth, maxHealth);
            return stats;
        }

        [Test]
        public void New_StartsAtFullHealth()
        {
            var health = new HealthPool(StatsWithMaxHealth(100f));

            Assert.AreEqual(100f, health.Current, 0.001f);
            Assert.AreEqual(100f, health.MaxHealth, 0.001f);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void TakeDamage_ReducesHealth_AndDoesNotKillAboveZero()
        {
            var health = new HealthPool(StatsWithMaxHealth(100f));

            bool killed = health.TakeDamage(30f);

            Assert.IsFalse(killed);
            Assert.AreEqual(70f, health.Current, 0.001f);
        }

        [Test]
        public void TakeDamage_ReturnsTrueOnlyOnTheKillingHit()
        {
            var health = new HealthPool(StatsWithMaxHealth(100f));

            Assert.IsTrue(health.TakeDamage(150f));
            Assert.AreEqual(0f, health.Current, 0.001f);
            Assert.IsTrue(health.IsDead);

            // Hits after death are ignored, so PlayerDied can't be raised twice.
            Assert.IsFalse(health.TakeDamage(10f));
        }

        [Test]
        public void TakeDamage_IgnoresZeroAndNegativeAmounts()
        {
            var health = new HealthPool(StatsWithMaxHealth(100f));

            Assert.IsFalse(health.TakeDamage(0f));
            Assert.IsFalse(health.TakeDamage(-20f));
            Assert.AreEqual(100f, health.Current, 0.001f);
        }

        [Test]
        public void MaxHealth_IsReadThroughStatModifiers()
        {
            var stats = StatsWithMaxHealth(100f);
            stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.PercentAdd, 0.5f), this);

            var health = new HealthPool(stats);

            Assert.AreEqual(150f, health.MaxHealth, 0.001f);
            Assert.AreEqual(150f, health.Current, 0.001f);
        }

        [Test]
        public void OnMaxHealthChanged_GainHealsByTheAmountGained()
        {
            var stats = StatsWithMaxHealth(100f);
            var health = new HealthPool(stats);
            health.TakeDamage(40f);

            stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.Flat, 20f), this);
            health.OnMaxHealthChanged();

            Assert.AreEqual(120f, health.MaxHealth, 0.001f);
            Assert.AreEqual(80f, health.Current, 0.001f);
        }

        [Test]
        public void OnMaxHealthChanged_LossClampsCurrentHealth()
        {
            var stats = StatsWithMaxHealth(100f);
            var health = new HealthPool(stats);
            var attachment = new object();

            stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.Flat, 50f), attachment);
            health.OnMaxHealthChanged();
            Assert.AreEqual(150f, health.Current, 0.001f);

            stats.RemoveAllFrom(attachment);
            bool killed = health.OnMaxHealthChanged();

            Assert.IsFalse(killed);
            Assert.AreEqual(100f, health.Current, 0.001f);
        }

        [Test]
        public void OnMaxHealthChanged_DroppingMaxToZeroKills()
        {
            var stats = StatsWithMaxHealth(100f);
            var health = new HealthPool(stats);

            stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.PercentMult, -1f), this);

            Assert.IsTrue(health.OnMaxHealthChanged());
            Assert.IsTrue(health.IsDead);
        }
    }
}
