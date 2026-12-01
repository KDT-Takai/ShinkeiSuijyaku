using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // v3: FR-006〜FR-012, FR-016, FR-018, FR-019, FR-023 → M1〜M5, M7, M10
    public class MemoryRulesTests
    {
        static MemoryRules NewGame(int players = 2) =>
            new MemoryRules(Enumerable.Repeat(PlayerKind.Human, players).ToArray(), TestLayouts.Adjacent());

        // Flips two face-down cards of different ranks (ranks are known from the test layout).
        static void Miss(MemoryRules game)
        {
            int first = Enumerable.Range(0, Board.CardCount).First(i => game.States[i] == CardState.FaceDown);
            int second = Enumerable.Range(0, Board.CardCount)
                .First(i => game.States[i] == CardState.FaceDown && TestLayouts.RankAt(i) != TestLayouts.RankAt(first));
            game.TryFlip(first);
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(second));
            game.ResolveMismatch();
        }

        // Pair k of the test layout: indices 2k and 2k+1 (same rank).
        static void TakePair(MemoryRules game, int pair)
        {
            game.TryFlip(pair * 2);
            Assert.AreEqual(FlipResult.Match, game.TryFlip(pair * 2 + 1));
        }

        // --- M1 ---

        [Test]
        public void InitialState_52FaceDown_AllCountersZero_Player1First()
        {
            var game = NewGame();

            Assert.AreEqual(52, game.States.Count);
            Assert.That(game.States, Is.All.EqualTo(CardState.FaceDown));
            CollectionAssert.AreEqual(new[] { 0, 0 }, game.Scores);
            CollectionAssert.AreEqual(new[] { 0, 0 }, game.Pairs);
            CollectionAssert.AreEqual(new[] { 0, 0 }, game.Misses);
            Assert.AreEqual(0, game.MatchedPairs);
            Assert.AreEqual(0, game.TotalMisses);
            Assert.AreEqual(0, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
            Assert.IsFalse(game.IsFinished);
            Assert.IsEmpty(game.Winners);
        }

        [Test]
        public void ScoreConstants_MatchTheWorkshopSpec()
        {
            Assert.AreEqual(100, MemoryRules.MatchPoints);
            Assert.AreEqual(10, MemoryRules.MissPenalty);
        }

        // --- M2 ---

        [Test]
        public void FirstFlip_TurnsCardFaceUp_AndAwaitsSecond()
        {
            var game = NewGame();

            Assert.AreEqual(FlipResult.First, game.TryFlip(5));
            Assert.AreEqual(CardState.FaceUp, game.States[5]);
            Assert.AreEqual(TurnPhase.AwaitingSecond, game.Phase);
            Assert.AreEqual(5, game.FirstIndex);
        }

        // --- M3 ---

        [Test]
        public void SameRank_Match_StaysFaceUp_Plus100_PairPlus1_SamePlayerContinues()
        {
            var game = NewGame();

            game.TryFlip(0);                                   // SA
            Assert.AreEqual(FlipResult.Match, game.TryFlip(1)); // HA

            Assert.AreEqual(CardState.Matched, game.States[0]);
            Assert.AreEqual(CardState.Matched, game.States[1]);
            Assert.AreEqual(Card.Id(0, 1), game.VisibleCard(0), "matched cards stay face up");
            CollectionAssert.AreEqual(new[] { 100, 0 }, game.Scores);
            CollectionAssert.AreEqual(new[] { 1, 0 }, game.Pairs);
            Assert.AreEqual(0, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
            Assert.AreEqual(1, game.MatchedPairs);
        }

        [Test]
        public void SameRank_DifferentColourSuits_IsAlsoAMatch()
        {
            var game = NewGame();

            game.TryFlip(0);                                    // SA
            Assert.AreEqual(FlipResult.Match, game.TryFlip(26)); // DA
        }

        [Test]
        public void DifferentRank_SameSuit_IsAMiss()
        {
            var game = NewGame();

            game.TryFlip(0);                                       // SA
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(2)); // S2
        }

        [Test]
        public void Mismatch_IsJudgedImmediately_MissPlus1_ScoreFloorZero()
        {
            var game = NewGame();

            game.TryFlip(0);
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(2));

            CollectionAssert.AreEqual(new[] { 1, 0 }, game.Misses);
            CollectionAssert.AreEqual(new[] { 0, 0 }, game.Scores, "score never goes below 0");
            Assert.AreEqual(1, game.TotalMisses);
            Assert.AreEqual(TurnPhase.ShowingMismatch, game.Phase);
            Assert.AreEqual(CardState.FaceUp, game.States[0]);
            Assert.AreEqual(CardState.FaceUp, game.States[2]);
        }

        [Test]
        public void Mismatch_Minus10FromPositiveScore()
        {
            var game = NewGame();
            TakePair(game, 0);   // 100
            Miss(game);          // 90

            CollectionAssert.AreEqual(new[] { 90, 0 }, game.Scores);
        }

        [Test]
        public void DuringMismatch_FurtherFlipsAreRejected()
        {
            var game = NewGame();
            game.TryFlip(0);
            game.TryFlip(2);

            Assert.AreEqual(FlipResult.Rejected, game.TryFlip(4));
            Assert.AreEqual(CardState.FaceDown, game.States[4]);
        }

        [Test]
        public void ResolveMismatch_TurnsBothFaceDown_AndPassesTurn()
        {
            var game = NewGame();
            game.TryFlip(0);
            game.TryFlip(2);

            game.ResolveMismatch();

            Assert.AreEqual(CardState.FaceDown, game.States[0]);
            Assert.AreEqual(CardState.FaceDown, game.States[2]);
            Assert.AreEqual(1, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
            Assert.AreEqual(-1, game.FirstIndex);
            Assert.AreEqual(-1, game.SecondIndex);
        }

        [Test]
        public void ResolveMismatch_OutsideShowingMismatch_DoesNothing()
        {
            var game = NewGame();
            game.ResolveMismatch();

            Assert.AreEqual(0, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
        }

        [Test]
        public void CountersArePerPlayer()
        {
            var game = NewGame();
            Miss(game);           // P1 miss
            TakePair(game, 1);    // P2 match

            CollectionAssert.AreEqual(new[] { 0, 100 }, game.Scores);
            CollectionAssert.AreEqual(new[] { 0, 1 }, game.Pairs);
            CollectionAssert.AreEqual(new[] { 1, 0 }, game.Misses);
        }

        // --- M4 ---

        [Test]
        public void SameCardAsSecond_IsRejected()
        {
            var game = NewGame();
            game.TryFlip(6);

            Assert.AreEqual(FlipResult.Rejected, game.TryFlip(6));
            Assert.AreEqual(TurnPhase.AwaitingSecond, game.Phase);
        }

        [Test]
        public void MatchedCard_IsRejected()
        {
            var game = NewGame();
            TakePair(game, 0);

            Assert.AreEqual(FlipResult.Rejected, game.TryFlip(0));
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
        }

        [TestCase(-1)]
        [TestCase(52)]
        public void OutOfRangeIndex_IsRejected(int index)
        {
            Assert.AreEqual(FlipResult.Rejected, NewGame().TryFlip(index));
        }

        // --- M5 ---

        [Test]
        public void All26PairsMatched_IsCleared_AndFurtherFlipsRejected()
        {
            var game = NewGame();
            for (int pair = 0; pair < 25; pair++) TakePair(game, pair);
            Assert.IsFalse(game.IsFinished);

            TakePair(game, 25);

            Assert.AreEqual(TurnPhase.Cleared, game.Phase);
            Assert.IsTrue(game.IsFinished);
            Assert.AreEqual(26, game.MatchedPairs);
            Assert.AreEqual(FlipResult.Rejected, game.TryFlip(0));
        }

        [Test]
        public void ManyMisses_NeverEndTheGame()
        {
            var game = NewGame();
            for (int i = 0; i < 50; i++) Miss(game);

            Assert.AreEqual(50, game.TotalMisses);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
            Assert.IsFalse(game.IsFinished);
        }

        // --- M7 ---

        [Test]
        public void ThreePlayers_TurnRotatesInOrder_AndWrapsToPlayer1()
        {
            var game = NewGame(3);
            var order = new List<int> { game.CurrentPlayer };
            for (int i = 0; i < 3; i++)
            {
                Miss(game);
                order.Add(game.CurrentPlayer);
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, order);
        }

        // --- M10 ---

        [Test]
        public void Cleared_WinnerHasHighestScore()
        {
            var game = NewGame();
            for (int pair = 0; pair < 20; pair++) TakePair(game, pair);   // P1 2000
            Miss(game);                                                   // P1 1990
            for (int pair = 20; pair < 26; pair++) TakePair(game, pair);  // P2 600

            CollectionAssert.AreEqual(new[] { 1990, 600 }, game.Scores);
            CollectionAssert.AreEqual(new[] { 0 }, game.Winners);
        }

        [Test]
        public void TiedTopScores_AreADraw()
        {
            var game = NewGame();
            for (int pair = 0; pair < 11; pair++) TakePair(game, pair);   // P1 1100
            Miss(game);                                                   // P1 1090
            for (int pair = 11; pair < 24; pair++) TakePair(game, pair);  // P2 1300
            Miss(game);                                                   // P2 1290
            TakePair(game, 24);                                           // P1 1190
            TakePair(game, 25);                                           // P1 1290

            Assert.AreEqual(TurnPhase.Cleared, game.Phase);
            CollectionAssert.AreEqual(new[] { 1290, 1290 }, game.Scores);
            CollectionAssert.AreEqual(new[] { 0, 1 }, game.Winners);
        }

        // --- FR-016 / FR-023 ---

        [Test]
        public void VisibleCard_HidesFaceDownCards()
        {
            var game = NewGame();
            Assert.AreEqual(-1, game.VisibleCard(3));

            game.TryFlip(3);
            Assert.AreEqual(Card.Id(1, 2), game.VisibleCard(3));   // H2
        }

        [Test]
        public void CardRevealed_IsRaisedWithCardId_WhenCardTurnsFaceUp()
        {
            var game = NewGame();
            var seen = new List<(int, int)>();
            game.CardRevealed += (index, card) => seen.Add((index, card));

            game.TryFlip(4);   // S3
            game.TryFlip(9);   // H5

            CollectionAssert.AreEqual(new[] { (4, Card.Id(0, 3)), (9, Card.Id(1, 5)) }, seen);
        }

        // --- FR-014 ---

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(5)]
        public void PlayerCountOutsideTwoToFour_Throws(int players)
        {
            Assert.Throws<ArgumentException>(() =>
                new MemoryRules(Enumerable.Repeat(PlayerKind.Human, players).ToArray(), TestLayouts.Adjacent()));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void PlayerCountTwoToFour_IsAccepted(int players)
        {
            var game = NewGame(players);
            Assert.AreEqual(players, game.Players.Count);
            Assert.AreEqual(players, game.Scores.Count);
            Assert.AreEqual(players, game.Pairs.Count);
            Assert.AreEqual(players, game.Misses.Count);
        }

        [Test]
        public void Reset_ClearsAllCounters()
        {
            var game = NewGame();
            TakePair(game, 0);
            Miss(game);

            game.Reset(TestLayouts.Adjacent());

            Assert.That(game.Scores, Is.All.EqualTo(0));
            Assert.That(game.Pairs, Is.All.EqualTo(0));
            Assert.That(game.Misses, Is.All.EqualTo(0));
            Assert.AreEqual(0, game.TotalMisses);
            Assert.AreEqual(0, game.MatchedPairs);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
        }

        // --- 002: 先バレ用の問い合わせ（FR-S01, FR-S03, FR-S08） ---

        [Test]
        public void CanFlip_MatchesWhatTryFlipAccepts()
        {
            var game = NewGame();
            Assert.IsTrue(game.CanFlip(0));
            Assert.IsFalse(game.CanFlip(-1));
            Assert.IsFalse(game.CanFlip(Board.CardCount));

            game.TryFlip(0);
            Assert.IsFalse(game.CanFlip(0), "same card as the first");
            Assert.IsTrue(game.CanFlip(1));

            game.TryFlip(1); // pair 0 matched
            Assert.IsFalse(game.CanFlip(0), "matched");
            Assert.IsFalse(game.CanFlip(1), "matched");

            game.TryFlip(2);
            game.TryFlip(4); // miss: ranks 2 and 3
            Assert.AreEqual(TurnPhase.ShowingMismatch, game.Phase);
            Assert.IsFalse(game.CanFlip(6), "while showing a mismatch");
        }

        [Test]
        public void CanFlip_IsFalseAfterClear()
        {
            var game = NewGame();
            for (int pair = 0; pair < Board.PairCount; pair++) TakePair(game, pair);
            Assert.IsTrue(game.IsFinished);
            Assert.IsFalse(game.CanFlip(0));
        }

        [Test]
        public void WouldMatch_TellsWhetherTheSecondCardMakesAPair()
        {
            var game = NewGame();
            Assert.IsFalse(game.WouldMatch(1), "no first card yet");

            game.TryFlip(0);
            Assert.IsTrue(game.WouldMatch(1));
            Assert.IsFalse(game.WouldMatch(2));
            Assert.IsFalse(game.WouldMatch(0), "the first card itself");
        }

        [Test]
        public void Queries_DoNotChangeState_OrRevealCards()
        {
            var game = NewGame();
            int revealed = 0;
            game.CardRevealed += (_, __) => revealed++;
            game.TryFlip(0);
            revealed = 0;

            game.CanFlip(1);
            game.WouldMatch(1);
            game.WouldMatch(2);

            Assert.AreEqual(0, revealed);
            Assert.AreEqual(CardState.FaceDown, game.States[1]);
            Assert.AreEqual(-1, game.VisibleCard(1));
            Assert.AreEqual(TurnPhase.AwaitingSecond, game.Phase);
        }
    }
}
