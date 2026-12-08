using System.Collections.Generic;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 006: FR-P11〜FR-P14, FR-P17 / SC-001
    public class PokerHandsTests
    {
        static PokerHand Eval(params string[] codes) => PokerHands.Evaluate(PokerLayouts.Ids(codes));

        [Test]
        public void TwoCards()
        {
            Assert.AreEqual(PokerHand.OnePair, Eval("S5", "H5"));
            Assert.AreEqual(PokerHand.None, Eval("S5", "S6"));
        }

        [Test]
        public void ThreeCards()
        {
            Assert.AreEqual(PokerHand.ThreeOfAKind, Eval("S9", "H9", "D9"));
            Assert.AreEqual(PokerHand.None, Eval("S9", "H9", "D2"), "a pair in three cards is no hand");
        }

        [Test]
        public void FourCards()
        {
            Assert.AreEqual(PokerHand.FourOfAKind, Eval("SK", "HK", "DK", "CK"));
            Assert.AreEqual(PokerHand.TwoPair, Eval("SK", "HK", "D2", "C2"));
            Assert.AreEqual(PokerHand.None, Eval("SK", "HK", "D2", "C3"), "a pair and two others is no hand");
            Assert.AreEqual(PokerHand.None, Eval("SK", "HK", "DK", "C3"), "three of a kind in four cards is no hand");
        }

        [Test]
        public void FiveCards()
        {
            Assert.AreEqual(PokerHand.Straight, Eval("S5", "H6", "D7", "C8", "S9"));
            Assert.AreEqual(PokerHand.Flush, Eval("H2", "H5", "H9", "HJ", "HK"));
            Assert.AreEqual(PokerHand.FullHouse, Eval("S3", "H3", "D3", "CQ", "SQ"));
            Assert.AreEqual(PokerHand.StraightFlush, Eval("D9", "D10", "DJ", "DQ", "DK"));
            Assert.AreEqual(PokerHand.None, Eval("S3", "H3", "D3", "C3", "SQ"), "four of a kind in five cards is no hand");
            Assert.AreEqual(PokerHand.None, Eval("S3", "H3", "D4", "C4", "SQ"), "two pair in five cards is no hand");
            Assert.AreEqual(PokerHand.None, Eval("S2", "H5", "D9", "CJ", "SK"));
        }

        [Test]
        public void AceIsLowOrHigh_NoWrap()
        {
            Assert.AreEqual(PokerHand.Straight, Eval("SA", "H2", "D3", "C4", "S5"));
            Assert.AreEqual(PokerHand.Straight, Eval("S10", "HJ", "DQ", "CK", "SA"));
            Assert.AreEqual(PokerHand.StraightFlush, Eval("C10", "CJ", "CQ", "CK", "CA"));
            Assert.AreEqual(PokerHand.None, Eval("SQ", "HK", "DA", "C2", "S3"), "K-A-2 does not wrap");
        }

        [Test]
        public void OneOrSixCards_AreNoHand()
        {
            Assert.AreEqual(PokerHand.None, Eval("SA"));
            Assert.AreEqual(PokerHand.None, Eval("S5", "H6", "D7", "C8", "S9", "S10"));
        }

        [Test]
        public void Points()
        {
            Assert.AreEqual(0, PokerHands.Points(PokerHand.None));
            Assert.AreEqual(100, PokerHands.Points(PokerHand.OnePair));
            Assert.AreEqual(300, PokerHands.Points(PokerHand.ThreeOfAKind));
            Assert.AreEqual(250, PokerHands.Points(PokerHand.TwoPair));
            Assert.AreEqual(1200, PokerHands.Points(PokerHand.FourOfAKind));
            Assert.AreEqual(500, PokerHands.Points(PokerHand.Straight));
            Assert.AreEqual(600, PokerHands.Points(PokerHand.Flush));
            Assert.AreEqual(800, PokerHands.Points(PokerHand.FullHouse));
            Assert.AreEqual(3000, PokerHands.Points(PokerHand.StraightFlush));
            Assert.AreEqual("ストレートフラッシュ", PokerHands.DisplayName(PokerHand.StraightFlush));
            Assert.AreEqual("役なし", PokerHands.DisplayName(PokerHand.None));
        }

        [Test]
        public void CanMakeAnyHand()
        {
            Assert.IsTrue(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("S2", "H2")), "a pair");
            Assert.IsTrue(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("H2", "H5", "H9", "HJ", "HK")), "five of a suit");
            Assert.IsTrue(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("S10", "HJ", "DQ", "CK", "SA")), "ace-high run");
            Assert.IsFalse(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("SQ", "HK", "DA", "C2", "S3")), "no wrap");
            Assert.IsFalse(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("S2", "H5", "D9", "CJ")));
            Assert.IsFalse(PokerHands.CanMakeAnyHand(PokerLayouts.Ids("SA")));
            Assert.IsFalse(PokerHands.CanMakeAnyHand(new List<int>()));
        }

        [Test]
        public void NewBest_OnlyWhenHigher()
        {
            Assert.IsTrue(PokerHands.IsNewBest(500, 600));
            Assert.IsFalse(PokerHands.IsNewBest(600, 600), "a tie is not a new best");
            Assert.IsFalse(PokerHands.IsNewBest(600, 100));
        }
    }

    static class PokerLayouts
    {
        const string Suits = "SHDC";
        static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        /// <summary>Card id from a code such as "SA", "H10", "DK".</summary>
        public static int Id(string code)
        {
            int suit = Suits.IndexOf(code[0]);
            int rank = System.Array.IndexOf(Ranks, code.Substring(1)) + 1;
            return Card.Id(suit, rank);
        }

        public static List<int> Ids(params string[] codes)
        {
            var ids = new List<int>();
            foreach (var code in codes) ids.Add(Id(code));
            return ids;
        }

        /// <summary>The given cards at positions 0, 1, 2, ...; every other card after them in id order.</summary>
        public static int[] Starting(params string[] codes)
        {
            var layout = new List<int>(Ids(codes));
            for (int id = 0; id < Card.Count; id++) if (!layout.Contains(id)) layout.Add(id);
            return layout.ToArray();
        }

        public static PlayerKind[] Solo() => new[] { PlayerKind.Human };

        public static PlayerKind[] TwoHumans() => new[] { PlayerKind.Human, PlayerKind.Human };
    }
}
