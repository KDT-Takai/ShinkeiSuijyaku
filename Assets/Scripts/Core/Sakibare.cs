namespace MemoryMatch.Core
{
    /// <summary>Pre-notice rate helpers (002 FR-S04). The rates themselves come from the custom mode (003 FR-H15).</summary>
    public static class SakibareRates
    {
        /// <summary>A miss fires at this fraction of the chosen rate ("ガセ").</summary>
        public const int MissDivisor = 5;

        /// <summary>Rate (%) used when the second card will not make a pair.</summary>
        public static int MissRate(int rate) => rate / MissDivisor;
    }

    /// <summary>Draws the pachinko-style pre-notice for a second card (002 FR-S02, FR-S04).</summary>
    public static class Sakibare
    {
        public const float PuchunDuration = 1.0f;
        public const float PokyunDuration = 0.8f;

        /// <summary>
        /// A matching second card fires at <paramref name="ratePercent"/>%, a miss at a fifth of it.
        /// A rate of 0 never fires and consumes no random numbers. Puchun and Pokyun are equally likely.
        /// </summary>
        public static SakibareKind Draw(bool wouldMatch, int ratePercent, DeterministicRandom rng)
        {
            int percent = wouldMatch ? ratePercent : SakibareRates.MissRate(ratePercent);
            if (percent <= 0 || rng.Next(100) >= percent)
            {
                return SakibareKind.None;
            }
            return rng.Next(2) == 0 ? SakibareKind.Puchun : SakibareKind.Pokyun;
        }

        public static float Duration(SakibareKind kind)
        {
            switch (kind)
            {
                case SakibareKind.Puchun: return PuchunDuration;
                case SakibareKind.Pokyun: return PokyunDuration;
                default: return 0f;
            }
        }
    }
}
