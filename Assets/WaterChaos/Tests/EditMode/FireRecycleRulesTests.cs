using NUnit.Framework;
using WaterChaos.Interaction;

namespace WaterChaos.Tests
{
    public class FireRecycleRulesTests
    {
        private const float Delay = 3f;

        private static bool CanRecycle(bool burning = false, bool inArea = false, bool reignitesOutdoors = false,
            bool keepWhenOut = false, float outFor = 5f)
        {
            return FireRecycleRules.CanRecycle(burning, inArea, reignitesOutdoors, keepWhenOut, outFor, Delay);
        }

        [Test]
        public void OutdoorFireOutLongEnough_IsRecycled()
        {
            Assert.IsTrue(CanRecycle());
        }

        [Test]
        public void BurningFire_IsKept()
        {
            Assert.IsFalse(CanRecycle(burning: true));
        }

        [Test]
        public void FireInRoom_IsKept_RoomLightsItAgain()
        {
            Assert.IsFalse(CanRecycle(inArea: true));
        }

        [Test]
        public void OutdoorFireThatReignites_IsKept()
        {
            Assert.IsFalse(CanRecycle(reignitesOutdoors: true));
        }

        [Test]
        public void FireSomeoneKeeps_IsKept()
        {
            Assert.IsFalse(CanRecycle(keepWhenOut: true));
        }

        [Test]
        public void FireJustPutOut_WaitsForDelay()
        {
            Assert.IsFalse(CanRecycle(outFor: Delay - 0.1f));
            Assert.IsTrue(CanRecycle(outFor: Delay));
        }
    }
}
