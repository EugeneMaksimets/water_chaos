using UnityEngine;

namespace WaterChaos.Hose
{
    /// <summary>
    /// Pulls a disconnected hose back into its connection point: keeps the line it was drawn along at the moment
    /// it was disconnected and shortens it from the nozzle end along that same line. The line already went round
    /// obstacles and lay on the ground, so the retracting hose never passes through walls or the floor.
    /// Look only.
    /// </summary>
    public sealed class HoseRetract
    {
        /// <summary>Shorter than this, in meters (m), the hose is fully in.</summary>
        public const float MinLength = 0.02f;

        /// <summary>Shortest retraction, in seconds (s), so even a short hose is seen going in.</summary>
        private const float MinDuration = 0.15f;

        private readonly Vector3[] _line = new Vector3[HoseTubeMesh.MaxRings];
        private readonly Vector3[] _points = new Vector3[HoseTubeMesh.MaxRings];
        private int _lineCount;
        private float _lineLength;
        private float _duration;
        private float _elapsed;

        /// <summary>The hose is still going in.</summary>
        public bool IsActive => _lineCount >= 2;

        /// <summary>The drawn line this frame; only the count <see cref="Step"/> returned is used.</summary>
        public Vector3[] Points => _points;

        /// <summary>Starts pulling the hose in along this line (anchor first, nozzle end last).</summary>
        /// <param name="topSpeed">Speed of the hose end at the very end of the retraction, in meters per second (m/s).</param>
        public void Begin(Vector3[] line, int count, float topSpeed)
        {
            count = Mathf.Min(count, Mathf.Min(line.Length, _line.Length));
            System.Array.Copy(line, _line, count);
            _lineCount = count;
            _lineLength = LineLength(_line, count);
            _elapsed = 0f;

            // The end speeds up as t²; it reaches topSpeed at the end when duration = 2 * length / topSpeed.
            _duration = Mathf.Max(MinDuration, 2f * _lineLength / Mathf.Max(0.01f, topSpeed));
        }

        /// <summary>The hose was connected again: no retraction.</summary>
        public void Stop()
        {
            _lineCount = 0;
        }

        /// <summary>Moves the retraction on; returns how many <see cref="Points"/> to draw (0 = fully in).</summary>
        /// <param name="deltaTime">Frame time, in seconds (s).</param>
        public int Step(float deltaTime)
        {
            if (!IsActive)
                return 0;

            _elapsed += deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            int count = Trim(_line, _lineCount, _lineLength * (1f - t * t), _points);
            if (count < 2)
                _lineCount = 0;

            return count;
        }

        /// <summary>
        /// The first keepLength meters (m) of the line, written to output; returns how many points.
        /// 0 when less than <see cref="MinLength"/> is kept.
        /// </summary>
        public static int Trim(Vector3[] line, int count, float keepLength, Vector3[] output)
        {
            if (count < 2 || keepLength < MinLength)
                return 0;

            output[0] = line[0];
            float left = keepLength;
            for (int i = 1; i < count; i++)
            {
                float segment = Vector3.Distance(line[i - 1], line[i]);
                if (segment >= left)
                {
                    output[i] = Vector3.Lerp(line[i - 1], line[i], left / segment);
                    return i + 1;
                }

                output[i] = line[i];
                left -= segment;
            }

            return count;
        }

        private static float LineLength(Vector3[] line, int count)
        {
            float length = 0f;
            for (int i = 1; i < count; i++)
                length += Vector3.Distance(line[i - 1], line[i]);

            return length;
        }
    }
}
