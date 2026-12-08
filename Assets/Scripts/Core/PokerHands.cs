using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>Poker hands of ポーカー衰弱 (006 FR-P11). Each hand has an exact card count.</summary>
    public enum PokerHand { None, OnePair, ThreeOfAKind, TwoPair, FourOfAKind, Straight, Flush, FullHouse, StraightFlush }

    /// <summary>Judges the cards turned up in a turn (006 research R2, R3). Pure functions.</summary>
    public static class PokerHands
    {
        public const int MinCards = 2;
        public const int MaxCards = 5;

        /// <summary>
        /// The hand made by exactly these cards (card ids). Only a hand of the same size as the cards counts:
        /// four cards holding one pair are no hand. When several hands fit, the one worth more.
        /// </summary>
        public static PokerHand Evaluate(IReadOnlyList<int> cards)
        {
            if (cards == null || cards.Count < MinCards || cards.Count > MaxCards) return PokerHand.None;

            var counts = new int[Card.RankCount + 1];
            foreach (int card in cards) counts[Card.Rank(card)]++;
            int most = 0, groups = 0;
            for (int rank = 1; rank <= Card.RankCount; rank++)
            {
                if (counts[rank] > most) most = counts[rank];
                if (counts[rank] > 0) groups++;
            }

            switch (cards.Count)
            {
                case 2: return most == 2 ? PokerHand.OnePair : PokerHand.None;
                case 3: return most == 3 ? PokerHand.ThreeOfAKind : PokerHand.None;
                case 4:
                    if (most == 4) return PokerHand.FourOfAKind;
                    return most == 2 && groups == 2 ? PokerHand.TwoPair : PokerHand.None;
            }

            if (most == 3 && groups == 2) return PokerHand.FullHouse;
            bool flush = true;
            for (int i = 1; i < cards.Count; i++) if (Card.Suit(cards[i]) != Card.Suit(cards[0])) flush = false;
            bool straight = groups == 5 && AnyRun(counts);
            if (straight && flush) return PokerHand.StraightFlush;
            if (flush) return PokerHand.Flush;
            return straight ? PokerHand.Straight : PokerHand.None;
        }

        public static PokerHand Evaluate(params int[] cards) => Evaluate((IReadOnlyList<int>)cards);

        public static int Points(PokerHand hand)
        {
            switch (hand)
            {
                case PokerHand.OnePair: return 100;
                case PokerHand.ThreeOfAKind: return 300;
                case PokerHand.TwoPair: return 250;
                case PokerHand.FourOfAKind: return 1200;
                case PokerHand.Straight: return 500;
                case PokerHand.Flush: return 600;
                case PokerHand.FullHouse: return 800;
                case PokerHand.StraightFlush: return 3000;
                default: return 0;
            }
        }

        public static string DisplayName(PokerHand hand)
        {
            switch (hand)
            {
                case PokerHand.OnePair: return "ペア";
                case PokerHand.ThreeOfAKind: return "スリーカード";
                case PokerHand.TwoPair: return "ツーペア";
                case PokerHand.FourOfAKind: return "フォーカード";
                case PokerHand.Straight: return "ストレート";
                case PokerHand.Flush: return "フラッシュ";
                case PokerHand.FullHouse: return "フルハウス";
                case PokerHand.StraightFlush: return "ストレートフラッシュ";
                default: return "役なし";
            }
        }

        /// <summary>
        /// Whether any hand can still be made from these cards (FR-P14): two of a rank, five of a suit,
        /// or five ranks in a row (A low or high, no wrap past K).
        /// </summary>
        public static bool CanMakeAnyHand(IEnumerable<int> cards)
        {
            var ranks = new int[Card.RankCount + 1];
            var suits = new int[Card.SuitCount];
            foreach (int card in cards)
            {
                if (++ranks[Card.Rank(card)] >= 2) return true;
                if (++suits[Card.Suit(card)] >= 5) return true;
            }
            return AnyRun(ranks);
        }

        /// <summary>Lowest rank of each straight: 1 (A-2-3-4-5) to 10 (10-J-Q-K-A).</summary>
        public static IEnumerable<int> StraightStarts()
        {
            for (int start = 1; start <= Card.RankCount - 3; start++) yield return start;
        }

        /// <summary>The rank at a step of a straight; 14 is the ace.</summary>
        public static int RankInRun(int start, int step)
        {
            int rank = start + step;
            return rank == Card.RankCount + 1 ? 1 : rank;
        }

        /// <summary>Whether a score beats the saved best (a tie does not, FR-P17).</summary>
        public static bool IsNewBest(int best, int score) => score > best;

        static bool AnyRun(int[] counts)
        {
            foreach (int start in StraightStarts()) if (Window(counts, start)) return true;
            return false;
        }

        static bool Window(int[] counts, int start)
        {
            for (int step = 0; step < 5; step++)
            {
                if (counts[RankInRun(start, step)] == 0) return false;
            }
            return true;
        }
    }
}
