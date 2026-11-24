namespace MemoryMatch.Core
{
    /// <summary>
    /// A playing card encoded as an id 0..51: suit = id / 13 (0=S, 1=H, 2=D, 3=C), rank = id % 13 + 1 (1=A ... 13=K).
    /// Two cards are a pair when their ranks are equal, whatever the suit (FR-008).
    /// </summary>
    public static class Card
    {
        public const int SuitCount = 4;
        public const int RankCount = 13;
        public const int Count = SuitCount * RankCount;

        static readonly string[] SuitLetters = { "S", "H", "D", "C" };
        static readonly string[] RankLabels = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        public static int Id(int suit, int rank) => suit * RankCount + (rank - 1);

        public static int Suit(int id) => id / RankCount;

        public static int Rank(int id) => id % RankCount + 1;

        public static bool IsPair(int a, int b) => Rank(a) == Rank(b);

        public static string RankLabel(int id) => RankLabels[Rank(id) - 1];

        /// <summary>Suit letter plus rank, e.g. "SA", "H10", "DK".</summary>
        public static string Code(int id) => SuitLetters[Suit(id)] + RankLabel(id);

        public static bool IsRed(int id) => Suit(id) == 1 || Suit(id) == 2;
    }
}
