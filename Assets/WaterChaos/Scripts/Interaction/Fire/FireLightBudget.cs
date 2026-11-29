using System.Collections.Generic;
using UnityEngine;

namespace WaterChaos.Interaction
{
    /// <summary>
    /// Picks which fires keep their light on: only the few nearest to the camera, because every realtime light
    /// costs on each object it touches and a spreading fire can have dozens of flames. Positions are in world space.
    /// </summary>
    public static class FireLightBudget
    {
        /// <summary>Sets lit[i] for the <paramref name="count"/> points nearest to <paramref name="from"/>, clears the rest.</summary>
        public static void Pick(IReadOnlyList<Vector3> points, Vector3 from, int count, bool[] lit)
        {
            for (int i = 0; i < points.Count; i++)
                lit[i] = false;

            int picks = Mathf.Min(count, points.Count);
            for (int pick = 0; pick < picks; pick++)
            {
                int nearest = -1;
                float nearestDistance = float.MaxValue;
                for (int i = 0; i < points.Count; i++)
                {
                    if (lit[i])
                        continue;

                    float distance = (points[i] - from).sqrMagnitude;
                    if (distance < nearestDistance)
                    {
                        nearest = i;
                        nearestDistance = distance;
                    }
                }

                lit[nearest] = true;
            }
        }
    }
}
