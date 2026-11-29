using NUnit.Framework;
using WaterChaos.Interaction;

namespace WaterChaos.Tests
{
    public class KnockbackTests
    {
        private const float Tolerance = 1e-4f;
        private const float MinForce = 40f;
        private const float FullForce = 200f;
        private const float MinDistance = 0.2f;
        private const float MaxDistance = 1.5f;

        private static float Distance(float force) =>
            Knockback.Distance(force, MinForce, FullForce, MinDistance, MaxDistance);

        [Test]
        public void Distance_AtKnockdownThreshold_IsMinimum()
        {
            Assert.AreEqual(MinDistance, Distance(MinForce), Tolerance);
        }

        [Test]
        public void Distance_AtFullForce_IsMaximum()
        {
            Assert.AreEqual(MaxDistance, Distance(FullForce), Tolerance);
        }

        [Test]
        public void Distance_HalfwayForce_IsHalfway()
        {
            Assert.AreEqual(0.85f, Distance(120f), Tolerance);
        }

        [Test]
        public void Distance_AboveFullForce_NeverExceedsMaximum()
        {
            Assert.AreEqual(MaxDistance, Distance(1000f), Tolerance);
        }

        [Test]
        public void Distance_InvalidForce_IsMinimum()
        {
            Assert.AreEqual(MinDistance, Distance(float.NaN), Tolerance);
        }

        [Test]
        public void Travelled_StartsAtZeroEndsAtDistanceAndSlowsDown()
        {
            Assert.AreEqual(0f, Knockback.Travelled(1.5f, 0f), Tolerance);
            Assert.AreEqual(1.5f, Knockback.Travelled(1.5f, 1f), Tolerance);
            // Decelerating: the first half covers more than half the distance.
            Assert.Greater(Knockback.Travelled(1.5f, 0.5f), 0.75f);
        }
    }
}
