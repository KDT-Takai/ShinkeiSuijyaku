namespace MemoryMatch.Core
{
    public static class Board
    {
        public const int Columns = 13;
        public const int Rows = 4;
        public const int CardCount = Columns * Rows;
        public const int PairCount = CardCount / 2;

        /// <summary>Returns the card id (0..51) at each position; every card appears exactly once.</summary>
        public static int[] Shuffle(DeterministicRandom rng)
        {
            var layout = new int[CardCount];
            for (int i = 0; i < CardCount; i++)
            {
                layout[i] = i;
            }

            // Fisher–Yates
            for (int i = CardCount - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (layout[i], layout[j]) = (layout[j], layout[i]);
            }
            return layout;
        }
    }
}
