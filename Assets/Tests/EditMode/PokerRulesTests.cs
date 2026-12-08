using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 006: FR-P05〜FR-P20 → P1〜P11, P13
    public class PokerRulesTests
    {
        static PokerRules Solo(params string[] first) =>
            new PokerRules(PokerLayouts.Solo(), PokerLayouts.Starting(first));

        static PokerRules Two(params string[] first) =>
            new PokerRules(PokerLayouts.TwoHumans(), PokerLayouts.Starting(first));

        static void Flip(PokerRules g, params int[] indexes)
        {
            foreach (int i in indexes) Assert.IsTrue(g.TryFlip(i), $"flip {i}");
        }

        // --- US1 ---

        [Test]
        public void Start_AllFaceDown_TenBursts()
        {
            var g = Solo();
            foreach (var s in g.States) Assert.AreEqual(CardState.FaceDown, s);
            Assert.AreEqual(0, g.Scores[0]);
            Assert.AreEqual(PokerRules.SoloBursts, g.BurstsLeft);
            Assert.AreEqual(PokerPhase.Flipping, g.Phase);
        }

        [Test]
        public void OneCard_CannotCall()
        {
            var g = Solo("S5", "H6");
            Flip(g, 0);
            Assert.IsFalse(g.CanCall);
            Assert.AreEqual(PokerHand.None, g.Call());
            Assert.AreEqual(PokerPhase.Flipping, g.Phase, "no bust either");
            Assert.AreEqual(PokerRules.SoloBursts, g.BurstsLeft);
        }

        [Test]
        public void FaceUpOrTaken_CannotFlip()
        {
            var g = Solo("S5", "H5", "D7");
            Flip(g, 0);
            Assert.IsFalse(g.TryFlip(0));
            Flip(g, 1);
            g.Call();
            Assert.IsFalse(g.TryFlip(0), "taken");
            Assert.IsFalse(g.TryFlip(-1));
            Assert.IsFalse(g.TryFlip(Board.CardCount));
        }

        [Test]
        public void CurrentHand_FollowsTheTurnedCards()
        {
            var g = Solo("S5", "H5", "D5", "C9");
            Flip(g, 0);
            Assert.AreEqual(PokerHand.None, g.CurrentHand);
            Flip(g, 1);
            Assert.AreEqual(PokerHand.OnePair, g.CurrentHand);
            Flip(g, 2);
            Assert.AreEqual(PokerHand.ThreeOfAKind, g.CurrentHand);
            Flip(g, 3);
            Assert.AreEqual(PokerHand.None, g.CurrentHand);
        }

        [Test]
        public void Pair_CallTakesThemAndKeepsTheTurn()
        {
            var g = Solo("S5", "H5");
            Flip(g, 0, 1);
            Assert.AreEqual(PokerHand.OnePair, g.Call());
            Assert.AreEqual(CardState.Matched, g.States[0]);
            Assert.AreEqual(CardState.Matched, g.States[1]);
            Assert.AreEqual(100, g.Scores[0]);
            Assert.AreEqual(1, g.Hands[0]);
            Assert.AreEqual(0, g.TurnCards.Count);
            Assert.AreEqual(PokerPhase.Flipping, g.Phase);
            Assert.IsTrue(g.TryFlip(2), "the turn goes on");
        }

        [Test]
        public void OneMore_MakesThreeOfAKind()
        {
            var g = Solo("S5", "H5", "D5");
            Flip(g, 0, 1, 2);
            Assert.AreEqual(PokerHand.ThreeOfAKind, g.Call());
            Assert.AreEqual(300, g.Scores[0]);
        }

        [Test]
        public void NoHand_CallBusts_ThenTheCardsTurnBack()
        {
            var g = Solo("S5", "H6");
            Flip(g, 0, 1);
            Assert.AreEqual(PokerHand.None, g.Call());
            Assert.AreEqual(PokerPhase.ShowingBust, g.Phase);
            Assert.AreEqual(PokerRules.SoloBursts - 1, g.BurstsLeft);
            Assert.AreEqual(CardState.FaceUp, g.States[0], "shown before turning back");
            Assert.IsFalse(g.TryFlip(2), "nothing while a bust is shown");

            g.ResolveBust();
            Assert.AreEqual(CardState.FaceDown, g.States[0]);
            Assert.AreEqual(CardState.FaceDown, g.States[1]);
            Assert.AreEqual(0, g.TurnCards.Count);
            Assert.AreEqual(PokerPhase.Flipping, g.Phase);
            Assert.AreEqual(0, g.Scores[0], "a bust costs no points");
        }

        [Test]
        public void FifthCard_NoHand_BustsByItself()
        {
            var g = Solo("S5", "H5", "D2", "C2", "S9");
            Flip(g, 0, 1, 2, 3);
            Assert.AreEqual(PokerHand.TwoPair, g.CurrentHand);
            Flip(g, 4);
            Assert.AreEqual(PokerPhase.ShowingBust, g.Phase, "two pair at four is gone at five");
        }

        [Test]
        public void FifthCard_Hand_IsTakenByItself()
        {
            var g = Solo("H2", "H5", "H9", "HJ", "HK");
            Flip(g, 0, 1, 2, 3, 4);
            Assert.AreEqual(PokerPhase.Flipping, g.Phase);
            Assert.AreEqual(600, g.Scores[0]);
            Assert.AreEqual(PokerHand.Flush, g.LastHand);
            Assert.AreEqual(CardState.Matched, g.States[4]);
        }

        [Test]
        public void NoSixthCard()
        {
            var g = Solo("S5", "H5", "D2", "C2", "S9");
            Flip(g, 0, 1, 2, 3, 4);
            Assert.AreEqual(5, g.TurnCards.Count);
            Assert.IsFalse(g.CanFlip(5));
            Assert.IsFalse(g.TryFlip(5));
            Assert.AreEqual(CardState.FaceDown, g.States[5]);
        }

        [Test]
        public void Solo_EndsWhenTheBurstsRunOut()
        {
            var g = Solo("S5", "H6");
            for (int i = 0; i < PokerRules.SoloBursts; i++)
            {
                Assert.IsFalse(g.IsFinished);
                Flip(g, 0, 1);
                g.Call();
                g.ResolveBust();
            }
            Assert.AreEqual(0, g.BurstsLeft);
            Assert.IsTrue(g.IsFinished);
            CollectionAssert.AreEqual(new[] { 0 }, g.Winners);
        }

        [Test]
        public void EndsWhenTheTableIsEmpty()
        {
            var g = new PokerRules(PokerLayouts.Solo(), TestLayouts.Adjacent());
            for (int k = 0; k < Board.PairCount; k++)
            {
                Assert.IsFalse(g.IsFinished, $"pair {k}");
                Flip(g, 2 * k, 2 * k + 1);
                Assert.AreEqual(PokerHand.OnePair, g.Call());
            }
            Assert.IsTrue(g.IsFinished);
            Assert.AreEqual(Board.PairCount * 100, g.Scores[0]);
            Assert.AreEqual(0, g.CardsLeft);
        }

        [Test]
        public void EndsWhenNoHandCanBeMade()
        {
            var g = new PokerRules(PokerLayouts.Solo(), TestLayouts.Adjacent());
            foreach (var hand in AllButAceAndFour())
            {
                Assert.IsFalse(g.IsFinished);
                Flip(g, hand);
                Assert.AreNotEqual(PokerHand.None, g.Call());
            }
            Assert.AreEqual(2, g.CardsLeft);
            Assert.IsTrue(g.IsFinished, "D-A and C-4 can make nothing");
        }

        [Test]
        public void Reset_StartsAgain()
        {
            var g = Solo("S5", "H5", "D7", "C8");
            Flip(g, 0, 1);
            g.Call();
            Flip(g, 2, 3);
            g.Call();
            g.Reset(PokerLayouts.Starting());
            Assert.AreEqual(0, g.Scores[0]);
            Assert.AreEqual(0, g.Hands[0]);
            Assert.AreEqual(PokerRules.SoloBursts, g.BurstsLeft);
            Assert.AreEqual(PokerPhase.Flipping, g.Phase);
            foreach (var s in g.States) Assert.AreEqual(CardState.FaceDown, s);
        }

        [Test]
        public void HiddenCardsAreNotVisible()
        {
            var g = Solo("S5");
            Assert.AreEqual(-1, g.VisibleCard(0));
            Flip(g, 0);
            Assert.AreEqual(PokerLayouts.Id("S5"), g.VisibleCard(0));
        }

        // --- US2 ---

        [Test]
        public void Match_BustPassesTheTurn_NoLimit()
        {
            var g = Two("S5", "H6");
            Assert.AreEqual(-1, g.BurstsLeft);
            for (int i = 0; i < PokerRules.SoloBursts + 2; i++)
            {
                Assert.AreEqual(i % 2, g.CurrentPlayer);
                Flip(g, 0, 1);
                g.Call();
                g.ResolveBust();
            }
            Assert.IsFalse(g.IsFinished);
        }

        [Test]
        public void Match_HandKeepsTheTurn()
        {
            var g = Two("S5", "H5", "D7", "C8");
            Flip(g, 0, 1);
            g.Call();
            Assert.AreEqual(0, g.CurrentPlayer);
            Flip(g, 2, 3);
            g.Call();
            g.ResolveBust();
            Assert.AreEqual(1, g.CurrentPlayer);
            Assert.AreEqual(100, g.Scores[0]);
        }

        [Test]
        public void Match_Winners()
        {
            var g = new PokerRules(PokerLayouts.TwoHumans(), TestLayouts.Adjacent());
            // P1 takes every pair: P1 wins alone.
            for (int k = 0; k < Board.PairCount; k++)
            {
                Flip(g, 2 * k, 2 * k + 1);
                g.Call();
            }
            Assert.IsTrue(g.IsFinished);
            CollectionAssert.AreEqual(new[] { 0 }, g.Winners);
        }

        [Test]
        public void Match_TieHasTwoWinners()
        {
            // The hands of EndsWhenNoHandCanBeMade, taken in turn: each player gets one three of a kind and 11 pairs.
            var g = new PokerRules(PokerLayouts.TwoHumans(), TestLayouts.Adjacent());
            var hands = AllButAceAndFour();
            for (int h = 0; h < hands.Count; h++)
            {
                Assert.AreEqual(h % 2, g.CurrentPlayer);
                Flip(g, hands[h]);
                Assert.AreNotEqual(PokerHand.None, g.Call());
                if (!g.IsFinished) PassTurn(g);
            }
            Assert.IsTrue(g.IsFinished);
            Assert.AreEqual(g.Scores[0], g.Scores[1]);
            CollectionAssert.AreEqual(new[] { 0, 1 }, g.Winners);
        }

        // Adjacent: 0..25 = S/H pairs of A..K, 26..51 = D/C pairs of A..K. Every hand except D-A (26) and C-4 (33).
        static System.Collections.Generic.List<int[]> AllButAceAndFour()
        {
            var hands = new System.Collections.Generic.List<int[]> { new[] { 0, 1, 27 }, new[] { 6, 7, 32 } };
            for (int k = 0; k < 13; k++)
            {
                if (k == 0 || k == 3) continue;
                hands.Add(new[] { 2 * k, 2 * k + 1 });
                hands.Add(new[] { 26 + 2 * k, 27 + 2 * k });
            }
            return hands;
        }

        // Busts with the first two face-down cards of different ranks, so the turn passes.
        static void PassTurn(PokerRules g)
        {
            int first = -1;
            for (int i = 0; i < Board.CardCount; i++)
            {
                if (g.States[i] != CardState.FaceDown) continue;
                if (first < 0) { first = i; continue; }
                if (TestLayouts.RankAt(i) == TestLayouts.RankAt(first)) continue;
                Flip(g, first, i);
                g.Call();
                g.ResolveBust();
                return;
            }
        }
    }
}
