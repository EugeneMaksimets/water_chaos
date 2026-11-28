using NUnit.Framework;
using UnityEngine;
using WaterChaos.Hose;

namespace WaterChaos.Tests
{
    public class HoseRetractTests
    {
        private const float Tolerance = 1e-4f;

        // L-shaped line: 2 m forward, then 2 m to the right; 4 m in total.
        private static readonly Vector3[] Line =
        {
            Vector3.zero,
            new Vector3(0f, 0f, 2f),
            new Vector3(2f, 0f, 2f)
        };

        [Test]
        public void Trim_KeepLengthInsideFirstSegment_EndsOnFirstSegment()
        {
            Vector3[] output = new Vector3[Line.Length];

            int count = HoseRetract.Trim(Line, Line.Length, 1f, output);

            Assert.AreEqual(2, count);
            Assert.AreEqual(Vector3.zero, output[0]);
            Assert.That(Vector3.Distance(new Vector3(0f, 0f, 1f), output[1]), Is.LessThan(Tolerance));
        }

        [Test]
        public void Trim_KeepLengthPastCorner_KeepsCornerAndFollowsLine()
        {
            Vector3[] output = new Vector3[Line.Length];

            int count = HoseRetract.Trim(Line, Line.Length, 3f, output);

            Assert.AreEqual(3, count);
            Assert.AreEqual(Line[1], output[1]);
            Assert.That(Vector3.Distance(new Vector3(1f, 0f, 2f), output[2]), Is.LessThan(Tolerance));
        }

        [Test]
        public void Trim_KeepLengthLongerThanLine_ReturnsWholeLine()
        {
            Vector3[] output = new Vector3[Line.Length];

            int count = HoseRetract.Trim(Line, Line.Length, 10f, output);

            Assert.AreEqual(Line.Length, count);
            Assert.AreEqual(Line[2], output[2]);
        }

        [Test]
        public void Trim_NothingKept_ReturnsZero()
        {
            Vector3[] output = new Vector3[Line.Length];

            Assert.AreEqual(0, HoseRetract.Trim(Line, Line.Length, 0f, output));
        }

        [Test]
        public void Step_AfterFullDuration_HoseIsGone()
        {
            HoseRetract retract = new HoseRetract();
            retract.Begin(Line, Line.Length, 8f); // 4 m at 8 m/s top speed → 1 s

            Assert.That(retract.Step(0.1f), Is.GreaterThanOrEqualTo(2));
            Assert.AreEqual(0, retract.Step(1f));
            Assert.IsFalse(retract.IsActive);
        }
    }
}
