using UnityEngine;

namespace WaterChaos.Water
{
    /// <summary>
    /// Pure geometry of the water stream: a simple parabola from the start nozzle.
    /// </summary>
    public static class WaterArc
    {
        /// <summary>
        /// Fills <paramref name="points"/> evenly along the arc, first point at origin, last at the stream end.
        /// Does not allocate; the caller owns and reuses the array.
        /// </summary>
        /// <param name="origin">Nozzle position in world space.</param>
        /// <param name="direction">Aim direction; normalized internally.</param>
        /// <param name="range">Distance along the aim direction, in meters (m).</param>
        /// <param name="drop">How far the stream end sinks below the aim line, in meters (m).</param>
        /// <param name="points">Output buffer; needs at least 2 elements.</param>
        public static void BuildPoints(
            Vector3 origin, 
            Vector3 direction, 
            float range, 
            float drop, 
            Vector3[] points)
        {
            BuildPoints(origin, direction, range, Vector3.down * drop, points);
        }

        /// <summary>
        /// Same arc, but the stream end is offset by an arbitrary vector (gravity + wind etc.).
        /// </summary>
        /// <param name="bend">Offset of the stream end from the aim line, in meters (m). Grows as t² along the arc.</param>
        public static void BuildPoints(
            Vector3 origin, 
            Vector3 direction, 
            float range, 
            Vector3 bend,
            Vector3[] points)
        {
            BuildPoints(origin, direction, range, bend, points, 1f);
        }

        /// <param name="tEnd">Where the arc stops: 1 = at range, above 1 = the same parabola keeps falling past range.</param>
        public static void BuildPoints(
            Vector3 origin,
            Vector3 direction,
            float range,
            Vector3 bend,
            Vector3[] points,
            float tEnd)
        {
            if (points == null || points.Length < 2)
                return;

            // This ensures the direction has a length of 1, and range controls the actual distance.
            Vector3 aim = direction.normalized;
            int lastIndex = points.Length - 1;

            // Distribute points evenly from 0 to 1 along the arc.
            // Each point moves forward linearly and is offset by bend quadratically
            // creating a parabolic trajectory.
            for (int i = 0; i <= lastIndex; i++)
            {
                float t = tEnd * i / lastIndex;
                points[i] = origin + aim * (range * t) + bend * (t * t);
            }
        }

        /// <summary>
        /// Fills points[start..] with water falling on from <paramref name="from"/>: it leaves along
        /// <paramref name="direction"/> at <paramref name="speed"/> and curves down under <paramref name="gravity"/>
        /// until it is <paramref name="maxDrop"/> below its start (the last point). Points are evenly spaced in time.
        /// Aimed up, the water rises only speed² / 2g before it turns down: a small arc, then a fall.
        /// </summary>
        /// <param name="speed">Speed the water leaves with, in meters per second (m/s).</param>
        /// <param name="gravity">Downward acceleration, in meters per second squared (m/s²).</param>
        /// <param name="maxDrop">How far below <paramref name="from"/> the fall ends, in meters (m).</param>
        public static void AppendFall(Vector3[] points, int start, Vector3 from, Vector3 direction, float speed,
            float gravity, float maxDrop)
        {
            if (points == null || start < 0 || start >= points.Length)
                return;

            Vector3 velocity = direction.normalized * speed;
            gravity = Mathf.Max(0.01f, gravity);
            // Time when y = from.y - maxDrop: vy·t - g·t²/2 = -maxDrop.
            float duration = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 2f * gravity * Mathf.Max(0f, maxDrop))) / gravity;
            int last = points.Length - 1;
            int steps = Mathf.Max(1, last - start);

            for (int i = start; i <= last; i++)
            {
                float t = duration * (i - start) / steps;
                points[i] = from + velocity * t + Vector3.down * (0.5f * gravity * t * t);
            }
        }

        /// <summary>
        /// Height of the arc where it is <paramref name="distance"/> meters (m) from <paramref name="from"/> on the ground
        /// plane (along the first <paramref name="count"/> points). False if the arc ends before it gets that far.
        /// </summary>
        public static bool TryGetHeightAt(Vector3[] points, int count, Vector3 from, float distance, out float height)
        {
            for (int i = 0; i < count - 1; i++)
            {
                float near = Flat(points[i] - from);
                float far = Flat(points[i + 1] - from);
                if (near <= distance && far >= distance)
                {
                    float t = far > near ? (distance - near) / (far - near) : 0f;
                    height = Mathf.Lerp(points[i].y, points[i + 1].y, t);
                    return true;
                }
            }

            height = 0f;
            return false;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>
        /// Shortens the arc to <paramref name="maxLength"/> meters (m) measured along it:
        /// the last kept point is moved onto that length. Returns how many points are kept (at least 2).
        /// </summary>
        public static int CutToLength(Vector3[] points, float maxLength)
        {
            if (points == null || points.Length < 2)
                return points == null ? 0 : points.Length;

            float length = 0f;
            for (int i = 0; i < points.Length - 1; i++)
            {
                float segment = Vector3.Distance(points[i], points[i + 1]);
                if (length + segment >= maxLength)
                {
                    float t = segment > 0f ? Mathf.Clamp01((maxLength - length) / segment) : 0f;
                    points[i + 1] = Vector3.Lerp(points[i], points[i + 1], t);
                    return i + 2;
                }

                length += segment;
            }

            return points.Length;
        }
    }
}