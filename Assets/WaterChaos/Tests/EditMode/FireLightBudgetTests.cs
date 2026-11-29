using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WaterChaos.Interaction;

namespace WaterChaos.Tests
{
    public class FireLightBudgetTests
    {
        private static readonly List<Vector3> Fires = new List<Vector3>
        {
            new Vector3(10f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(30f, 0f, 0f),
            new Vector3(0f, 0f, 3f),
        };

        [Test]
        public void Pick_LightsOnlyTheNearestFires()
        {
            bool[] lit = new bool[Fires.Count];

            FireLightBudget.Pick(Fires, Vector3.zero, 2, lit);

            Assert.AreEqual(new[] { false, true, false, true }, lit);
        }

        [Test]
        public void Pick_BudgetLargerThanFires_LightsAll()
        {
            bool[] lit = new bool[Fires.Count];

            FireLightBudget.Pick(Fires, Vector3.zero, 10, lit);

            Assert.AreEqual(new[] { true, true, true, true }, lit);
        }

        [Test]
        public void Pick_ZeroBudget_LightsNone()
        {
            bool[] lit = { true, true, true, true };

            FireLightBudget.Pick(Fires, Vector3.zero, 0, lit);

            Assert.AreEqual(new[] { false, false, false, false }, lit);
        }
    }
}
