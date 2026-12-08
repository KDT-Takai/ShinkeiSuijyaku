using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 008 FR-T05〜FR-T12 → T1〜T8
    public class ThirteenRulesTests
    {
        // Indices in TestLayouts.Adjacent: 2k and 2k+1 hold rank k+1 (and again from 26).
        const int A = 0, Five = 8, Six = 10, Seven = 12, Seven2 = 13, Nine = 16, Q = 22, K = 24, K2 = 25;

        static MemoryRules NewGame(int players = 2) =>
            new MemoryRules(Enumerable.Repeat(PlayerKind.Human, players).ToArray(), TestLayouts.Adjacent(),
                PairRule.SumThirteen);

        [Test]
        public void Value_IsTheNumber_AceOne_KingThirteen()
        {
            Assert.AreEqual(1, Card.Value(Card.Id(0, 1)));
            Assert.AreEqual(10, Card.Value(Card.Id(1, 10)));
            Assert.AreEqual(11, Card.Value(Card.Id(2, 11)));
            Assert.AreEqual(12, Card.Value(Card.Id(3, 12)));
            Assert.AreEqual(13, Card.Value(Card.Id(0, 13)));
        }

        [Test]
        public void SumsToThirteen_OnlyForPairsAddingToThirteen()
        {
            Assert.IsTrue(Card.SumsToThirteen(Card.Id(0, 1), Card.Id(1, 12)));
            Assert.IsTrue(Card.SumsToThirteen(Card.Id(2, 7), Card.Id(3, 6)));
            Assert.IsTrue(Card.SumsToThirteen(Card.Id(0, 3), Card.Id(0, 10)));
            Assert.IsFalse(Card.SumsToThirteen(Card.Id(0, 9), Card.Id(1, 5)));
            Assert.IsFalse(Card.SumsToThirteen(Card.Id(0, 7), Card.Id(1, 7)));
        }

        [Test]
        public void FirstCardKing_IsTakenAlone_AndTurnContinues()
        {
            var game = NewGame();

            Assert.AreEqual(FlipResult.Match, game.TryFlip(K));

            Assert.AreEqual(CardState.Matched, game.States[K]);
            Assert.AreEqual(100, game.Scores[0]);
            Assert.AreEqual(1, game.Pairs[0]);
            Assert.AreEqual(0, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
        }

        [Test]
        public void SumThirteen_TakesBoth_AndTurnContinues()
        {
            var game = NewGame();

            game.TryFlip(Q);
            Assert.AreEqual(FlipResult.Match, game.TryFlip(A));
            game.TryFlip(Seven);
            Assert.AreEqual(FlipResult.Match, game.TryFlip(Six));

            foreach (int i in new[] { Q, A, Seven, Six }) Assert.AreEqual(CardState.Matched, game.States[i]);
            Assert.AreEqual(200, game.Scores[0]);
            Assert.AreEqual(2, game.Pairs[0]);
            Assert.AreEqual(0, game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
        }

        [Test]
        public void OtherSum_IsMiss_TurnsBackAndPassesTurn()
        {
            var game = NewGame();
            game.TryFlip(K);   // 100 points first so the penalty shows

            game.TryFlip(Nine);
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(Five));
            Assert.AreEqual(TurnPhase.ShowingMismatch, game.Phase);
            Assert.AreEqual(90, game.Scores[0]);
            Assert.AreEqual(1, game.Misses[0]);

            game.ResolveMismatch();
            Assert.AreEqual(CardState.FaceDown, game.States[Nine]);
            Assert.AreEqual(CardState.FaceDown, game.States[Five]);
            Assert.AreEqual(1, game.CurrentPlayer);
        }

        [Test]
        public void SameNumber_IsMiss()
        {
            var game = NewGame();

            game.TryFlip(Seven);
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(Seven2));
            Assert.AreEqual(0, game.Scores[0], "never below zero");
        }

        [Test]
        public void SecondCardKing_TakesKingOnly_FirstReturns_SameTurn_NoPenalty()
        {
            var game = NewGame();

            game.TryFlip(Nine);
            Assert.AreEqual(FlipResult.Match, game.TryFlip(K));

            Assert.AreEqual(CardState.Matched, game.States[K]);
            Assert.AreEqual(CardState.FaceUp, game.States[Nine]);
            Assert.AreEqual(TurnPhase.ShowingReturn, game.Phase);
            Assert.AreEqual(100, game.Scores[0]);
            Assert.AreEqual(1, game.Pairs[0]);
            Assert.AreEqual(0, game.Misses[0]);
            Assert.IsFalse(game.CanFlip(Five), "no flips while the first card is shown");
            Assert.IsFalse(((ITable)game).ShowingMiss);

            game.ResolveReturn();
            Assert.AreEqual(CardState.FaceDown, game.States[Nine]);
            Assert.AreEqual(TurnPhase.AwaitingFirst, game.Phase);
            Assert.AreEqual(0, game.CurrentPlayer);
        }

        [Test]
        public void ResolveMismatch_DoesNothingWhileReturning_AndViceVersa()
        {
            var game = NewGame();
            game.TryFlip(Nine);
            game.TryFlip(K);
            game.ResolveMismatch();
            Assert.AreEqual(TurnPhase.ShowingReturn, game.Phase);

            var other = NewGame();
            other.TryFlip(Nine);
            other.TryFlip(Five);
            other.ResolveReturn();
            Assert.AreEqual(TurnPhase.ShowingMismatch, other.Phase);
        }

        [Test]
        public void TakingEveryCard_EndsTheGame_WithHighestScoreWinning()
        {
            var game = NewGame();
            var layout = TestLayouts.Adjacent();
            // Player 1 takes the four kings, then misses; player 2 clears the rest.
            foreach (int i in Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == 13)) game.TryFlip(i);
            game.TryFlip(Nine);
            game.TryFlip(Five);
            game.ResolveMismatch();

            for (int rank = 1; rank <= 6; rank++)
            {
                var low = Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == rank).ToList();
                var high = Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == 13 - rank).ToList();
                for (int n = 0; n < 4; n++)
                {
                    game.TryFlip(low[n]);
                    Assert.AreEqual(FlipResult.Match, game.TryFlip(high[n]));
                }
            }

            Assert.IsTrue(game.IsFinished);
            Assert.AreEqual(TurnPhase.Cleared, game.Phase);
            Assert.AreEqual(390, game.Scores[0]);
            Assert.AreEqual(2400, game.Scores[1]);
            CollectionAssert.AreEqual(new[] { 4, 48 }, game.CardsTaken, "cards, not takes: kings count one each");
            CollectionAssert.AreEqual(new[] { 4, 24 }, game.Pairs);
            CollectionAssert.AreEqual(new[] { 1 }, game.Winners);
        }

        [Test]
        public void KingsLeftLast_AreTakenOneByOne_ThenGameEnds()
        {
            var game = NewGame();
            var layout = TestLayouts.Adjacent();
            for (int rank = 1; rank <= 6; rank++)
            {
                var low = Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == rank).ToList();
                var high = Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == 13 - rank).ToList();
                for (int n = 0; n < 4; n++)
                {
                    game.TryFlip(low[n]);
                    game.TryFlip(high[n]);
                }
            }
            Assert.IsFalse(game.IsFinished);

            var kings = Enumerable.Range(0, 52).Where(i => Card.Rank(layout[i]) == 13).ToList();
            foreach (int k in kings) game.TryFlip(k);

            Assert.IsTrue(game.IsFinished);
            Assert.AreEqual(2800, game.Scores[0]);
        }

        [Test]
        public void ClassicRule_KingIsNotTakenAlone()
        {
            var game = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent());

            Assert.AreEqual(FlipResult.First, game.TryFlip(K));
            Assert.AreEqual(FlipResult.Match, game.TryFlip(K2));
            Assert.AreEqual(PairRule.SameRank, game.Rule);
        }

        [Test]
        public void Session_ResolvesReturnAfterTheDelay()
        {
            var session = new GameSession(TestLayouts.TwoHumans(), 1, TestLayouts.Adjacent(),
                pairRule: PairRule.SumThirteen);
            session.HandleClick(Nine);
            session.HandleClick(K);
            Assert.AreEqual(TurnPhase.ShowingReturn, session.Game.Phase);

            session.Tick(GameSession.MismatchDelay * 0.5f);
            Assert.AreEqual(TurnPhase.ShowingReturn, session.Game.Phase);
            session.Tick(GameSession.MismatchDelay);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[Nine]);
            Assert.AreEqual(0, session.Game.CurrentPlayer);
        }
    }
}
