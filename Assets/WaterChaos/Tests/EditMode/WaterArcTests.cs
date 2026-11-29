using NUnit.Framework;
using UnityEngine;
using WaterChaos.Water;

namespace WaterChaos.Tests
{
    public class WaterArcTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void BuildPoints_FirstPointIsOrigin()
        {
            Vector3 origin = new Vector3(1f, 2f, 3f);
            Vector3[] points = new Vector3[5];

            WaterArc.BuildPoints(origin, Vector3.forward, 10f, 2f, points);

            AssertApproximately(origin, points[0]);
        }

        [Test]
        public void BuildPoints_LastPointIsRangeAlongAimMinusDrop()
        {
            Vector3 expected = new Vector3(0f, -2f, 10f);
            Vector3[] points = new Vector3[5];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, 2f, points);

            AssertApproximately(expected, points[4]);
        }

        [Test]
        public void BuildPoints_MidPointDropsQuarterOfDrop()
        {
            Vector3 expected = new Vector3(0f, -0.5f, 5f);
            Vector3[] points = new Vector3[3];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, 2f, points);

            // Test for: t = 0.5 → drop * t² = 2 * 0.25
            AssertApproximately(expected, points[1]);
        }

        [Test]
        public void BuildPoints_NormalizesDirection()
        {
            Vector3 origin = Vector3.zero;
            Vector3 direction = new Vector3(0f, 0f, 5f);
            Vector3[] points = new Vector3[2];

            WaterArc.BuildPoints(origin, direction, 10f, 0f, points);

            AssertApproximately(new Vector3(0f, 0f, 10f), points[1]);
        }

        [Test]
        public void BuildPoints_ZeroRangeAndDrop_AllPointsAreOrigin()
        {
            Vector3 origin = new Vector3(1f, 2f, 3f);
            Vector3[] points = new Vector3[5];

            WaterArc.BuildPoints(origin, Vector3.forward, 0f, 0f, points);

            foreach(Vector3 point in points)
            {
                AssertApproximately(origin, point);
            }
        }

        [Test]
        public void BuildPoints_Bend_ShiftsLastPointByFullBend()
        {
            Vector3 bend = new Vector3(3f, -2f, 0f);
            Vector3[] points = new Vector3[5];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, bend, points);

            AssertApproximately(new Vector3(3f, -2f, 10f), points[4]);
        }

        [Test]
        public void BuildPoints_Bend_MidPointShiftsByQuarterOfBend()
        {
            Vector3 bend = new Vector3(4f, 0f, 0f);
            Vector3[] points = new Vector3[3];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, bend, points);

            // t = 0.5 → bend * t² = 4 * 0.25
            AssertApproximately(new Vector3(1f, 0f, 5f), points[1]);
        }

        [Test]
        public void BuildPoints_DropOverload_MatchesDownwardBend()
        {
            Vector3[] fromDrop = new Vector3[4];
            Vector3[] fromBend = new Vector3[4];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, 2f, fromDrop);
            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, Vector3.down * 2f, fromBend);

            for (int i = 0; i < fromDrop.Length; i++)
                AssertApproximately(fromDrop[i], fromBend[i]);
        }

        [Test]
        public void BuildPoints_TEndAboveOne_ContinuesParabolaPastRange()
        {
            var points = new Vector3[5];

            WaterArc.BuildPoints(Vector3.zero, Vector3.forward, 10f, Vector3.down * 2f, points, 2f);

            // t = 2: forward = 10 * 2, drop = 2 * 2^2
            AssertApproximately(new Vector3(0f, -8f, 20f), points[4]);
        }

        [Test]
        public void CutToLength_InsideSegment_MovesLastKeptPointToLength()
        {
            var points = new[] { Vector3.zero, new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 4f), new Vector3(0f, 0f, 6f) };

            int kept = WaterArc.CutToLength(points, 3f);

            Assert.That(kept, Is.EqualTo(3));
            AssertApproximately(new Vector3(0f, 0f, 3f), points[2]);
        }

        [Test]
        public void CutToLength_ArcShorterThanLength_KeepsAllPoints()
        {
            var points = new[] { Vector3.zero, new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 2f) };

            int kept = WaterArc.CutToLength(points, 3f);

            Assert.That(kept, Is.EqualTo(3));
            AssertApproximately(new Vector3(0f, 0f, 2f), points[2]);
        }

        [Test]
        public void CutToLength_FirstSegmentLongerThanLength_KeepsTwoPoints()
        {
            var points = new[] { Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 20f) };

            int kept = WaterArc.CutToLength(points, 3f);

            Assert.That(kept, Is.EqualTo(2));
            AssertApproximately(new Vector3(0f, 0f, 3f), points[1]);
        }

        private static void AssertApproximately(Vector3 expected, Vector3 actual)
        {
            Assert.That(
                Vector3.Distance(expected, actual),
                Is.LessThan(Tolerance), 
                $"Expected {expected}, got {actual}");
        }

        [Test]
        public void AppendFall_StartsAtGivenPointAndEndsMaxDropBelow()
        {
            Vector3[] points = new Vector3[10];
            Vector3 start = new Vector3(1f, 5f, 2f);

            WaterArc.AppendFall(points, 2, start, Vector3.forward, 4f, 9.81f, 30f);

            Assert.That(Vector3.Distance(start, points[2]), Is.LessThan(1e-4f));
            Assert.AreEqual(start.y - 30f, points[9].y, 1e-3f);
        }

        [Test]
        public void AppendFall_AimedUp_RisesALittleThenFallsDown()
        {
            Vector3[] points = new Vector3[40];
            Vector3 start = Vector3.zero;

            WaterArc.AppendFall(points, 0, start, Vector3.up, 4f, 9.81f, 30f);

            float highest = float.MinValue;
            for (int i = 0; i < points.Length; i++)
                highest = Mathf.Max(highest, points[i].y);

            // v² / 2g = 16 / 19.62 ≈ 0.82 m: a small arc, not a second long stream.
            Assert.That(highest, Is.GreaterThan(0.5f).And.LessThan(0.9f));
            Assert.AreEqual(-30f, points[39].y, 1e-3f);
        }

        [Test]
        public void AppendFall_KeepsMovingAlongTheHorizontalDirection()
        {
            Vector3[] points = new Vector3[10];

            WaterArc.AppendFall(points, 0, Vector3.zero, new Vector3(1f, 1f, 0f), 4f, 9.81f, 10f);

            Assert.Greater(points[9].x, points[5].x);
            Assert.Greater(points[5].x, 0f);
            Assert.AreEqual(0f, points[9].z, 1e-4f);
        }

        [Test]
        public void TryGetHeightAt_InterpolatesHeightWhereTheArcPassesTheDistance()
        {
            Vector3[] points = { new Vector3(0f, 2f, 0f), new Vector3(0f, 1.5f, 4f), new Vector3(0f, 0f, 8f) };

            bool passes = WaterArc.TryGetHeightAt(points, 3, Vector3.zero, 6f, out float height);

            Assert.IsTrue(passes);
            Assert.AreEqual(0.75f, height, 1e-4f);
        }

        [Test]
        public void TryGetHeightAt_ArcEndsShort_ReturnsFalse()
        {
            Vector3[] points = { new Vector3(0f, 2f, 0f), new Vector3(0f, 0f, 5f) };

            Assert.IsFalse(WaterArc.TryGetHeightAt(points, 2, Vector3.zero, 6f, out _));
        }

        [Test]
        public void TryGetHeightAt_UsesOnlyVisiblePoints()
        {
            Vector3[] points = { new Vector3(0f, 2f, 0f), new Vector3(0f, 1f, 3f), new Vector3(0f, 0f, 10f) };

            Assert.IsFalse(WaterArc.TryGetHeightAt(points, 2, Vector3.zero, 6f, out _));
        }
    }
}
