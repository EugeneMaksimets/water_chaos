using UnityEngine;

namespace WaterChaos.Interaction
{
    /// <summary>
    /// How far a stream that knocks a character down pushes them back along the stream:
    /// the minimum at the knockdown force, growing evenly with the force up to the maximum at full force.
    /// Forces are in newtons (N), distances in meters (m).
    /// </summary>
    public static class Knockback
    {
        public static float Distance(float force, float minForce, float fullForce, float minDistance, float maxDistance)
        {
            if (float.IsNaN(force) || fullForce <= minForce)
                return minDistance;

            float share = Mathf.Clamp01((force - minForce) / (fullForce - minForce));
            return Mathf.Lerp(minDistance, maxDistance, share);
        }

        /// <summary>Distance covered after share <paramref name="t"/> (0..1) of the push: fast at first, then slowing down.</summary>
        public static float Travelled(float distance, float t)
        {
            t = Mathf.Clamp01(t);
            return distance * (1f - (1f - t) * (1f - t));
        }

        /// <summary>
        /// Flat unit direction (no height) from <paramref name="center"/> to <paramref name="position"/>;
        /// zero when the position is right above or below the center (the caller picks a fallback).
        /// </summary>
        public static Vector3 AwayFrom(Vector3 center, Vector3 position)
        {
            Vector3 away = Vector3.ProjectOnPlane(position - center, Vector3.up);
            return away.sqrMagnitude < 0.0001f ? Vector3.zero : away.normalized;
        }
    }
}
