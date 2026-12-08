using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // v4: FR-024〜FR-027, FR-029, FR-033 → A1〜A4, A6
    public class BoardEventDetectorTests
    {
        MemoryRules rules;
        BoardSnapshot before;

        [SetUp]
        public void SetUp()
        {
            rules = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent());
            before = BoardSnapshot.From(rules, restartCount: 0);
        }

        List<BoardEvent> Step(int restartCount = 0)
        {
            var after = BoardSnapshot.From(rules, restartCount);
            var events = BoardEventDetector.Diff(before, after);
            before = after;
            return events;
        }

        // 008: a king taken on its own is a match of one card.
        [Test]
        public void ThirteenKingAlone_IsMatchedWithOneCard()
        {
            rules = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent(), PairRule.SumThirteen);
            before = BoardSnapshot.From(rules, restartCount: 0);

            rules.TryFlip(24);
            var events = Step();

            var match = events.Single(e => e.Kind == BoardEventKind.Matched);
            CollectionAssert.AreEqual(new[] { 24 }, match.Indexes.ToArray());
            Assert.AreEqual(100, match.ScoreDelta);
            Assert.AreEqual("Match 24 P1 +100", match.Describe());
        }

        // 008: a second-card king is taken; the first card is shown and returned without a miss or turn change.
        [Test]
        public void ThirteenSecondKing_MatchedThenFirstFlipsBack_NoMiss()
        {
            rules = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent(), PairRule.SumThirteen);
            before = BoardSnapshot.From(rules, restartCount: 0);

            rules.TryFlip(16);
            rules.TryFlip(24);
            var events = Step();
            Assert.IsTrue(events.Any(e => e.Kind == BoardEventKind.Matched && e.Indexes.SequenceEqual(new[] { 24 })));
            Assert.IsFalse(events.Any(e => e.Kind == BoardEventKind.Missed));

            rules.ResolveReturn();
            events = Step();
            Assert.AreEqual(1, events.Count(e => e.Kind == BoardEventKind.FlippedBack && e.IndexA == 16));
            Assert.IsFalse(events.Any(e => e.Kind == BoardEventKind.TurnChanged));
        }

        [Test]
        public void NoChange_NoEvents()
        {
            Assert.IsEmpty(Step());
        }

        [Test]
        public void FirstFlip_IsFlipped()
        {
            rules.TryFlip(5);

            var events = Step();

            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(BoardEventKind.Flipped, events[0].Kind);
            Assert.AreEqual(5, events[0].IndexA);
        }

        [Test]
        public void Match_IsFlippedThenMatched_WithPlayerAndPlus100()
        {
            rules.TryFlip(0);
            Step();
            rules.TryFlip(1);

            var events = Step();

            CollectionAssert.AreEqual(new[] { BoardEventKind.Flipped, BoardEventKind.Matched }, events.Select(e => e.Kind));
            Assert.AreEqual(1, events[0].IndexA);
            var match = events[1];
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, new[] { match.IndexA, match.IndexB });
            Assert.AreEqual(0, match.Player);
            Assert.AreEqual(100, match.ScoreDelta);
        }

        [Test]
        public void BothCardsInOneFrame_StillGivesMatch()
        {
            rules.TryFlip(0);
            rules.TryFlip(1);

            var events = Step();

            CollectionAssert.AreEqual(
                new[] { BoardEventKind.Flipped, BoardEventKind.Flipped, BoardEventKind.Matched },
                events.Select(e => e.Kind));
        }

        [Test]
        public void Mismatch_IsMissed_WithZeroDeltaWhenScoreIsZero()
        {
            rules.TryFlip(0);
            rules.TryFlip(2);

            var miss = Step().Single(e => e.Kind == BoardEventKind.Missed);

            CollectionAssert.AreEquivalent(new[] { 0, 2 }, new[] { miss.IndexA, miss.IndexB });
            Assert.AreEqual(0, miss.Player);
            Assert.AreEqual(0, miss.ScoreDelta);
        }

        [Test]
        public void Mismatch_WithScore_HasMinus10()
        {
            rules.TryFlip(0);
            rules.TryFlip(1);
            Step();
            rules.TryFlip(2);
            rules.TryFlip(4);

            var miss = Step().Single(e => e.Kind == BoardEventKind.Missed);

            Assert.AreEqual(-10, miss.ScoreDelta);
        }

        [Test]
        public void ResolveMismatch_IsFlippedBackTwice_ThenTurnChanged()
        {
            rules.TryFlip(0);
            rules.TryFlip(2);
            Step();
            rules.ResolveMismatch();

            var events = Step();

            CollectionAssert.AreEqual(
                new[] { BoardEventKind.FlippedBack, BoardEventKind.FlippedBack, BoardEventKind.TurnChanged },
                events.Select(e => e.Kind));
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, events.Take(2).Select(e => e.IndexA));
            Assert.AreEqual(1, events[2].Player);
        }

        [Test]
        public void LastPair_IsMatchedThenCleared()
        {
            for (int pair = 0; pair < 25; pair++)
            {
                rules.TryFlip(pair * 2);
                rules.TryFlip(pair * 2 + 1);
            }
            Step();
            rules.TryFlip(50);
            rules.TryFlip(51);

            var kinds = Step().Select(e => e.Kind).ToArray();

            Assert.AreEqual(BoardEventKind.Matched, kinds[kinds.Length - 2]);
            Assert.AreEqual(BoardEventKind.Cleared, kinds[kinds.Length - 1]);
        }

        [Test]
        public void Restart_IsOnlyRestarted()
        {
            rules.TryFlip(0);
            rules.TryFlip(2);
            Step();
            rules.Reset(TestLayouts.Adjacent());

            var events = Step(restartCount: 1);

            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(BoardEventKind.Restarted, events[0].Kind);
        }

        [Test]
        public void Describe_GivesShortTextForVerification()
        {
            Assert.AreEqual("Flip 12", new BoardEvent(BoardEventKind.Flipped, 12).Describe());
            Assert.AreEqual("Match 3,40 P1 +100", new BoardEvent(BoardEventKind.Matched, 3, 40, 0, 100).Describe());
            Assert.AreEqual("Miss 5,7 P2 -10", new BoardEvent(BoardEventKind.Missed, 5, 7, 1, -10).Describe());
            Assert.AreEqual("FlipBack 5", new BoardEvent(BoardEventKind.FlippedBack, 5).Describe());
            Assert.AreEqual("Turn P2", new BoardEvent(BoardEventKind.TurnChanged, player: 1).Describe());
            Assert.AreEqual("Clear", new BoardEvent(BoardEventKind.Cleared).Describe());
            Assert.AreEqual("Restart", new BoardEvent(BoardEventKind.Restarted).Describe());
        }
    }
}
