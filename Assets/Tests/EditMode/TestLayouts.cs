using System.Collections.Generic;

namespace MemoryMatch.Core.Tests
{
    static class TestLayouts
    {
        // Same-rank cards sit next to each other:
        // indices 0..25  = S1,H1, S2,H2, ... S13,H13   (pair k = indices 2k, 2k+1, rank k+1)
        // indices 26..51 = D1,C1, D2,C2, ... D13,C13   (pair k = indices 2k, 2k+1, rank k-12)
        public static int[] Adjacent()
        {
            var layout = new List<int>();
            for (int rank = 1; rank <= 13; rank++)
            {
                layout.Add(Card.Id(0, rank));
                layout.Add(Card.Id(1, rank));
            }
            for (int rank = 1; rank <= 13; rank++)
            {
                layout.Add(Card.Id(2, rank));
                layout.Add(Card.Id(3, rank));
            }
            return layout.ToArray();
        }

        /// <summary>Rank of the card at an index of <see cref="Adjacent"/> (known to the test, not read from the game).</summary>
        public static int RankAt(int index) => (index % 26) / 2 + 1;

        public static PlayerKind[] TwoHumans() => new[] { PlayerKind.Human, PlayerKind.Human };
    }
}
