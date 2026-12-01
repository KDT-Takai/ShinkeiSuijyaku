namespace MemoryMatch.Core
{
    /// <summary>The hold (保留) effect: draw, length and the colour shown over time (003 FR-H02〜FR-H05).</summary>
    public static class Horyu
    {
        /// <summary>Seconds between colour steps.</summary>
        public const float StepInterval = 0.7f;
        /// <summary>Seconds the final colour is shown after the last step.</summary>
        public const float FinalHold = 0.8f;
        /// <summary>Seconds a hold that stays white is shown.</summary>
        public const float WhiteHold = 1.2f;

        /// <summary>
        /// Draws a hold for a second card: null for none, otherwise its final colour.
        /// A rate of 0 consumes no random numbers.
        /// </summary>
        public static HoryuColor? Draw(bool wouldMatch, EffectProfile profile, DeterministicRandom rng)
        {
            int percent = wouldMatch ? profile.HoryuHitRate : profile.HoryuMissRate;
            if (percent <= 0)
            {
                return null;
            }
            // One draw split into two independent parts: the upper part decides whether the hold fires,
            // the last three digits pick the colour. (Two consecutive xorshift draws are correlated: a small
            // first value skewed the colour of rare holds.)
            int value = rng.Next(100 * 1000);
            if (value / 1000 >= percent)
            {
                return null;
            }
            var table = wouldMatch ? profile.HitColors : profile.MissColors;
            int roll = value % 1000;
            int sum = 0;
            for (int c = 0; c < table.Count; c++)
            {
                sum += table[c];
                if (roll < sum) return (HoryuColor)c;
            }
            return HoryuColor.White;
        }

        /// <summary>Length of a hold that ends at this colour.</summary>
        public static float Duration(HoryuColor final) =>
            final == HoryuColor.White ? WhiteHold : (int)final * StepInterval + FinalHold;

        /// <summary>Colour shown <paramref name="t"/> seconds into a hold: white, then one step every 0.7 s up to the final colour.</summary>
        public static HoryuColor ColorAt(HoryuColor final, float t)
        {
            int steps = t <= 0f ? 0 : (int)(t / StepInterval);
            return steps >= (int)final ? final : (HoryuColor)steps;
        }
    }
}
