using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 006: FR-P21〜FR-P23 → P12
    public class PokerCpuStrategyTests
    {
        PokerRules game;
        CpuMemory memory;
        DeterministicRandom rng;

        void Setup(int capacity, params string[] first)
        {
            game = new PokerRules(new[] { PlayerKind.Cpu }, PokerLayouts.Starting(first));
            memory = new CpuMemory(capacity);
            memory.Attach(game);
            rng = new DeterministicRandom(7);
        }

        void Setup(params string[] first) => Setup(int.MaxValue, first);

        // Shows two cards and busts them, so the CPU has seen them.
        void Show(int a, int b)
        {
            Assert.IsTrue(game.TryFlip(a));
            Assert.IsTrue(game.TryFlip(b));
            Assert.AreEqual(PokerHand.None, game.Call());
            game.ResolveBust();
        }

        // Lets the CPU play until it calls; returns the hand it took.
        PokerHand PlayTurn()
        {
            for (int step = 0; step < PokerHands.MaxCards + 1; step++)
            {
                int move = PokerCpuStrategy.Next(game, memory, rng);
                if (move == PokerCpuStrategy.Call) return game.Call();
                Assert.IsTrue(game.TryFlip(move), $"flip {move}");
                if (game.TurnCards.Count == 0) return game.LastHand;   // taken by the fifth card
            }
            Assert.Fail("the CPU never called");
            return PokerHand.None;
        }

        [Test]
        public void RememberedPairs_MakeTwoPair()
        {
            Setup("S5", "H6", "D5", "C6");
            Show(0, 1);
            Show(2, 3);
            Assert.AreEqual(PokerHand.TwoPair, PlayTurn(), "two pair (250) beats one pair (100)");
            Assert.AreEqual(250, game.Scores[0]);
        }

        [Test]
        public void TakesTheHighestSureHand()
        {
            Setup("S5", "S6", "H5", "H6", "D5", "D9", "C5", "C9");
            Show(0, 1);
            Show(2, 3);
            Show(4, 5);
            Show(6, 7);
            Assert.AreEqual(PokerHand.FourOfAKind, PlayTurn(), "four of a kind (1200) beats a full house (800)");
        }

        [Test]
        public void RememberedStraight()
        {
            Setup("S2", "H3", "D4", "C5", "S6", "HK");
            Show(0, 1);
            Show(2, 3);
            Show(4, 5);
            Assert.AreEqual(PokerHand.Straight, PlayTurn());
            Assert.AreEqual(500, game.Scores[0]);
        }

        [Test]
        public void LuckyFirstCard_GrowsIntoThreeOfAKind()
        {
            Setup("S5", "H6", "H5", "S7", "D5");
            Show(0, 1);
            Show(2, 3);
            Assert.IsTrue(game.TryFlip(4), "the first card happens to be a third 5");
            Assert.AreEqual(PokerHand.ThreeOfAKind, PlayTurn());
        }

        [Test]
        public void NothingKnown_FlipsAnUnseenCard_AndDoesNotCallWithoutAHand()
        {
            Setup("S5", "H6");
            int first = PokerCpuStrategy.Next(game, memory, rng);
            Assert.GreaterOrEqual(first, 0);
            Assert.IsFalse(memory.TryGetCard(first, out _));

            Assert.IsTrue(game.TryFlip(0));
            Assert.IsTrue(game.TryFlip(1));
            int next = PokerCpuStrategy.Next(game, memory, rng);
            Assert.AreNotEqual(PokerCpuStrategy.Call, next, "no hand yet: one more card");
            Assert.AreEqual(CardState.FaceDown, game.States[next]);
        }

        [Test]
        public void SecondCardPair_Calls()
        {
            Setup("S5", "H5");
            Assert.IsTrue(game.TryFlip(0));
            Assert.IsTrue(game.TryFlip(1));
            Assert.AreEqual(PokerCpuStrategy.Call, PokerCpuStrategy.Next(game, memory, rng), "no gamble beyond a sure hand");
        }

        [Test]
        public void TakenCardsAreForgotten()
        {
            Setup("S5", "H5", "D5", "C9");
            Show(0, 3);
            Assert.IsTrue(game.TryFlip(1));
            Assert.IsTrue(game.TryFlip(2));
            Assert.AreEqual(PokerHand.OnePair, game.Call());
            Assert.IsFalse(memory.TryGetCard(1, out _));
            int move = PokerCpuStrategy.Next(game, memory, rng);
            Assert.AreEqual(CardState.FaceDown, game.States[move], "never a taken card");
        }

        [Test]
        public void SmallMemory_ForgetsOldCards()
        {
            Setup(4, "S5", "H6", "D7", "C8", "H9", "SJ", "D5");
            Show(0, 1);   // S5 seen first ...
            Show(2, 3);
            Show(4, 5);   // ... and pushed out of a memory of four
            Assert.IsTrue(game.TryFlip(6));   // D5
            Assert.IsFalse(memory.TryGetCard(0, out _), "it no longer knows where the other 5 is");
            Assert.AreNotEqual(PokerCpuStrategy.Call, PokerCpuStrategy.Next(game, memory, rng));
        }

        [Test]
        public void FullMemory_RemembersOldCards()
        {
            Setup("S5", "H6", "D7", "C8", "H9", "SJ", "D5");
            Show(0, 1);
            Show(2, 3);
            Show(4, 5);
            Assert.IsTrue(game.TryFlip(6));   // D5
            Assert.AreEqual(PokerHand.Straight, PlayTurn(), "5-6-7-8-9 from what it saw first (500 beats the pair of 5s)");
        }
    }
}
