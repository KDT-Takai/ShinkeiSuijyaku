using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // FR-006, FR-010, FR-014 → M2, M4
    public class GameSessionTests
    {
        static GameSession NewSession(params PlayerKind[] players) =>
            new GameSession(players.Length == 0 ? TestLayouts.TwoHumans() : players, seed: 1, initialLayout: TestLayouts.Adjacent());

        [Test]
        public void Flip_TurnsCardUnderCursor()
        {
            var session = NewSession();
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);

            Assert.AreEqual(CardState.FaceUp, session.Game.States[1]);
            Assert.AreEqual(1, session.Cursor.Index);
        }

        [Test]
        public void ArrowKeys_MoveCursor()
        {
            var session = NewSession();
            session.HandleInput(InputCommand.Down);
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Left);
            session.HandleInput(InputCommand.Up);
            session.HandleInput(InputCommand.Right);

            Assert.AreEqual(1, session.Cursor.Index);
        }

        [Test]
        public void Click_MovesCursorAndFlipsThatCard()
        {
            var session = NewSession();
            session.HandleClick(15);

            Assert.AreEqual(15, session.Cursor.Index);
            Assert.AreEqual(CardState.FaceUp, session.Game.States[15]);
        }

        [Test]
        public void Click_OutsideBoard_IsIgnored()
        {
            var session = NewSession();
            session.HandleClick(-1);
            session.HandleClick(Board.CardCount);

            Assert.AreEqual(0, session.Cursor.Index);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
        }

        [Test]
        public void DuringMismatch_ClickIsIgnored()
        {
            var session = NewSession();
            MakeMismatch(session);

            session.HandleClick(5);

            Assert.AreEqual(2, session.Cursor.Index);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[5]);
        }

        [Test]
        public void OnCpuTurn_ClickIsIgnored()
        {
            var session = NewSession(PlayerKind.Cpu, PlayerKind.Human);
            session.HandleClick(5);

            Assert.AreEqual(0, session.Cursor.Index);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[5]);
        }

        // Flips card 0 (SA) then card 2 (S2).
        static void MakeMismatch(GameSession session)
        {
            session.HandleInput(InputCommand.Flip);
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);
        }

        [Test]
        public void DuringMismatch_FlipAndArrowsAreIgnored()
        {
            var session = NewSession();
            MakeMismatch(session);

            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);

            Assert.AreEqual(2, session.Cursor.Index);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[3]);
            Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);
        }

        [Test]
        public void Mismatch_IsResolvedAfterOneSecond_NotBefore()
        {
            var session = NewSession();
            MakeMismatch(session);

            session.Tick(0.5f);
            session.Tick(0.4f);
            Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);

            session.Tick(0.2f);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[0]);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[2]);
            Assert.AreEqual(1, session.Game.CurrentPlayer);
        }

        [Test]
        public void MismatchDelay_IsOneSecond_ByDefault()
        {
            Assert.AreEqual(1.0f, NewSession().MismatchDelay);
        }

        // --- 005: settings ---

        [Test]
        public void SlowFlipBack_KeepsTheMissedPairUpLonger()
        {
            var session = NewSession();
            session.UseSettings(new SettingsMenu(FlipBackSpeed.Slow));
            MakeMismatch(session);

            session.Tick(1.1f);
            Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);
            session.Tick(SettingsMenu.Delay(FlipBackSpeed.Slow) - 1.1f + 0.05f);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
        }

        [Test]
        public void FastFlipBack_TurnsTheMissedPairBackSooner()
        {
            var session = NewSession();
            session.UseSettings(new SettingsMenu(FlipBackSpeed.Fast));
            MakeMismatch(session);

            session.Tick(SettingsMenu.Delay(FlipBackSpeed.Fast) + 0.05f);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
        }

        // Takes the pair 0/1 (+100), then misses with 2 and 4.
        static void MatchThenMiss(GameSession session)
        {
            session.HandleClick(0);
            session.HandleClick(1);
            session.HandleClick(2);
            session.HandleClick(4);
        }

        [Test]
        public void PenaltyOn_AMissCostsPoints()
        {
            var session = NewSession();
            MatchThenMiss(session);
            Assert.AreEqual(MemoryRules.MatchPoints - MemoryRules.MissPenalty, session.Game.Scores[0]);
        }

        [Test]
        public void PenaltyOff_AMissCostsNothing_ButStillCounts()
        {
            var session = NewSession();
            session.UseSettings(new SettingsMenu(missPenalty: false));
            MatchThenMiss(session);
            Assert.AreEqual(MemoryRules.MatchPoints, session.Game.Scores[0]);
            Assert.AreEqual(1, session.Game.Misses[0]);
        }

        [Test]
        public void TurningThePenaltyOffInTheMenu_AppliesFromTheNextFlip()
        {
            var session = NewSession();
            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick(SettingsMenu.PenaltyRow);
            session.HandleInput(InputCommand.ToggleSettings);
            MatchThenMiss(session);
            Assert.AreEqual(MemoryRules.MatchPoints, session.Game.Scores[0]);
        }

        // --- FR-015, FR-020 → M5, M8, SC-003 ---

        static int FaceUpCount(GameSession session) =>
            System.Linq.Enumerable.Count(session.Game.States, s => s == CardState.FaceUp);

        [Test]
        public void CpuStepInterval_IsPointSixSeconds()
        {
            Assert.AreEqual(0.6f, GameSession.CpuStepInterval);
        }

        [Test]
        public void CpuTurn_FlipsOneCardPerInterval()
        {
            var session = NewSession(PlayerKind.Cpu, PlayerKind.Human);

            session.Tick(0.5f);
            Assert.AreEqual(0, FaceUpCount(session) + session.Game.MatchedPairs * 2);

            session.Tick(0.15f);
            Assert.AreEqual(1, FaceUpCount(session));

            session.Tick(0.6f);
            Assert.AreEqual(2, FaceUpCount(session) + session.Game.MatchedPairs * 2);
        }

        [Test]
        public void CpuTurn_IgnoresHumanFlipAndArrows()
        {
            var session = NewSession(PlayerKind.Cpu, PlayerKind.Human);

            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);

            Assert.AreEqual(0, session.Cursor.Index);
            Assert.AreEqual(0, FaceUpCount(session));
        }

        [Test]
        public void HumanTurn_IsNotPlayedByCpu()
        {
            var session = NewSession(PlayerKind.Human, PlayerKind.Cpu);
            session.Tick(5f);

            Assert.AreEqual(0, FaceUpCount(session));
            Assert.AreEqual(0, session.Game.CurrentPlayer);
        }

        [Test]
        public void AllCpu_PlaysToTheEndWithoutInput()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu }, seed: 99);
            for (int i = 0; i < 20000 && !session.Game.IsFinished; i++)
            {
                session.Tick(0.1f);
            }

            Assert.AreEqual(TurnPhase.Cleared, session.Game.Phase);
            Assert.AreEqual(26, session.Game.MatchedPairs);
            Assert.AreEqual(26, System.Linq.Enumerable.Sum(session.Game.Pairs));
            Assert.IsNotEmpty(session.Game.Winners);
        }

        [Test]
        public void AfterClear_FlipAndArrowsAreIgnored()
        {
            var session = NewSession();
            for (int pair = 0; pair < 26; pair++)
            {
                session.Game.TryFlip(pair * 2);
                session.Game.TryFlip(pair * 2 + 1);
            }
            Assert.AreEqual(TurnPhase.Cleared, session.Game.Phase);

            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);
            Assert.AreEqual(0, session.Cursor.Index);
        }

        // --- FR-003, FR-021 → M6, M11 ---

        static void AssertInitialState(GameSession session)
        {
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown));
            Assert.That(session.Game.Scores, Is.All.EqualTo(0));
            Assert.That(session.Game.Pairs, Is.All.EqualTo(0));
            Assert.That(session.Game.Misses, Is.All.EqualTo(0));
            Assert.AreEqual(0, session.Game.TotalMisses);
            Assert.AreEqual(0, session.Game.CurrentPlayer);
            Assert.AreEqual(TurnPhase.AwaitingFirst, session.Game.Phase);
            Assert.AreEqual(0, session.Cursor.Index);
            Assert.AreEqual(0, session.Memory.Count);
            Assert.IsEmpty(session.Game.Winners);
        }

        [Test]
        public void Restart_DuringPlay_ReturnsToInitialState()
        {
            var session = NewSession();
            session.HandleInput(InputCommand.Flip);
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);   // pair 0 matched
            session.HandleInput(InputCommand.Down);

            session.HandleInput(InputCommand.Restart);

            AssertInitialState(session);
            Assert.AreEqual(1, session.RestartCount);
        }

        [Test]
        public void Restart_DuringMismatch_ReturnsToInitialState_AndTimerIsReset()
        {
            var session = NewSession();
            MakeMismatch(session);
            session.Tick(0.9f);

            session.HandleInput(InputCommand.Restart);
            AssertInitialState(session);

            // A stale mismatch timer must not affect the new game.
            session.HandleInput(InputCommand.Flip);
            session.HandleInput(InputCommand.Down);
            session.HandleInput(InputCommand.Flip);
            if (session.Game.Phase == TurnPhase.ShowingMismatch)
            {
                session.Tick(0.2f);
                Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);
            }
        }

        [Test]
        public void Restart_DuringCpuTurn_ReturnsToInitialState()
        {
            var session = NewSession(PlayerKind.Cpu, PlayerKind.Human);
            session.Tick(0.7f);

            session.HandleInput(InputCommand.Restart);

            AssertInitialState(session);
            session.Tick(0.5f);
            Assert.AreEqual(0, FaceUpCount(session), "CPU step timer must restart from zero");
        }

        [Test]
        public void Restart_AfterClear_ReturnsToInitialState()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed: 3);
            for (int i = 0; i < 20000 && !session.Game.IsFinished; i++) session.Tick(0.1f);
            Assert.IsTrue(session.Game.IsFinished);

            session.HandleInput(InputCommand.Restart);

            AssertInitialState(session);
        }

        static int[] LayoutOf(GameSession session) =>
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                System.Linq.Enumerable.Range(0, Board.CardCount), session.Game.CardAt));

        [Test]
        public void SameSeed_SameLayout_AlsoAfterSameNumberOfRestarts()
        {
            var a = new GameSession(TestLayouts.TwoHumans(), seed: 5);
            var b = new GameSession(TestLayouts.TwoHumans(), seed: 5);
            CollectionAssert.AreEqual(LayoutOf(a), LayoutOf(b));

            int[] before = LayoutOf(a);
            a.HandleInput(InputCommand.Restart);
            a.HandleInput(InputCommand.Restart);
            b.HandleInput(InputCommand.Restart);
            b.HandleInput(InputCommand.Restart);

            CollectionAssert.AreEqual(LayoutOf(a), LayoutOf(b));
            CollectionAssert.AreNotEqual(before, LayoutOf(a), "restart reshuffles");
        }
    }
}
