using System;
using ARLaserTag.Combat;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    [TestFixture]
    public class CombatTests
    {
        private const float k_Eps = 1e-4f;

        [Test]
        public void Health_DamageKillRestore()
        {
            var health = new Health(100f);
            DamageResult first = health.TakeDamage(30f);
            Assert.AreEqual(30f, first.Applied, k_Eps);
            Assert.IsFalse(first.Killed);
            Assert.AreEqual(0.7f, health.Ratio, k_Eps);

            DamageResult last = health.TakeDamage(90f);
            Assert.AreEqual(70f, last.Applied, k_Eps, "Chỉ tính phần máu thật sự mất");
            Assert.IsTrue(last.Killed);
            Assert.AreEqual(0f, health.Current);

            Assert.IsFalse(health.TakeDamage(10f).HasEffect, "Đã hết máu thì không bị hạ lần nữa");
            health.Restore();
            Assert.IsTrue(health.IsAlive);
            Assert.AreEqual(100f, health.Current, k_Eps);
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        [TestCase(float.NegativeInfinity)]
        public void Health_IgnoresInvalidDamage(float amount)
        {
            var health = new Health(100f);
            health.TakeDamage(50f);
            Assert.IsFalse(health.TakeDamage(amount).HasEffect);
            Assert.AreEqual(50f, health.Current, k_Eps);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Health_RejectsInvalidMax(float max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(max));
        }

        [TestCase(0f, 90f)]
        [TestCase(0.75f, 58.5f)]
        [TestCase(1.5f, 27f)]
        [TestCase(1.51f, 0f)]
        public void Blast_FallsOffToThirtyPercentAtEdge(float distance, float expected)
        {
            Assert.AreEqual(expected, BlastDamage.At(distance, 1.5f, 90f, 0.3f), 1e-3f);
        }

        [Test]
        public void Blast_WithoutRadius_DoesNothing()
        {
            Assert.AreEqual(0f, BlastDamage.At(0f, 0f, 90f, 0.3f));
        }
    }
}
