using System;

namespace MemoryMatch.Core
{
    /// <summary>Unity-independent maths for the table art and score counters (v5, FR-028, FR-030).</summary>
    public static class ArtMath
    {
        /// <summary>
        /// Anti-aliased coverage (0..1) of a pixel centre at (x, y) by a rounded rectangle centred on the origin.
        /// Uses the signed distance to the shape with a one-pixel ramp.
        /// </summary>
        public static float RoundedRectCoverage(float x, float y, float width, float height, float radius)
        {
            float qx = Math.Abs(x) - (width / 2f - radius);
            float qy = Math.Abs(y) - (height / 2f - radius);
            float outside = (float)Math.Sqrt(Math.Max(qx, 0f) * Math.Max(qx, 0f) + Math.Max(qy, 0f) * Math.Max(qy, 0f));
            float inside = Math.Min(Math.Max(qx, qy), 0f);
            float distance = outside + inside - radius;
            return Clamp01(0.5f - distance);
        }

        /// <summary>Displayed score while counting from one value to another; t is 0..1 (ease-out).</summary>
        public static int CountUp(int from, int to, float t)
        {
            float k = 1f - (float)Math.Pow(1f - Clamp01(t), 3);
            return (int)Math.Round(from + (to - from) * k);
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
