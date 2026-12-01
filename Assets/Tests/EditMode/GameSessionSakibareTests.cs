using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 002: FR-S01〜FR-S07, 001 FR-021 → S1〜S6, SC-002, SC-005
    // 003: rates come from an effect profile instead of a percentage (002 Change log MODIFIED).
    public class GameSessionSakibareTests
    {
        /// <summary>Pre-notice only (no hold effect), at the given rate.</summary>
        static EffectProfile SakibareOnly(int rate) =>
            new EffectProfile(rate, 0, 0, CustomModes.StandardHitColors, CustomModes.StandardMissColors);

        // Adjacent layout: pair k is at indices 2k and 2k+1.
        static GameSession NewSession(int rate, params PlayerKind[] players) =>
            new GameSession(players.Length == 0 ? TestLayouts.TwoHumans() : players, seed: 1,
                initialLayout: TestLayouts.Adjacent(), profile: SakibareOnly(rate));

        static int FaceUpCount(GameSession session) => session.Game.States.Count(s => s == CardState.FaceUp);

        // Longer than both effects (Puchun 1.0 s, Pokyun 0.8 s).
        const float PastEffect = 1.05f;

        [Test]
        public void DefaultRate_IsZero_SoExistingBehaviourIsUnchanged()
        {
            var session = new GameSession(TestLayouts.TwoHumans(), seed: 1, initialLayout: TestLayouts.Adjacent());
            Assert.AreEqual(0, session.SakibareRate);

            session.HandleClick(0);
            session.HandleClick(1);

            Assert.IsFalse(session.IsSakibareActive);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
        }

        [Test]
        public void FirstCard_IsNeverDrawn()
        {
            var session = NewSession(100);
            session.HandleClick(0);

            Assert.IsFalse(session.IsSakibareActive);
            Assert.AreEqual(0, session.SakibareCount);
            Assert.AreEqual(CardState.FaceUp, session.Game.States[0]);
        }

        [Test]
        public void SecondCard_OnAMatchAtHundred_IsHeldFaceDown()
        {
            var session = NewSession(100);
            session.HandleClick(0);
            session.HandleClick(1);

            Assert.IsTrue(session.IsSakibareActive);
            Assert.AreEqual(1, session.PendingIndex);
            Assert.AreNotEqual(SakibareKind.None, session.PendingKind);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[1]);
            Assert.AreEqual(-1, session.Game.VisibleCard(1));
            Assert.AreEqual(TurnPhase.AwaitingSecond, session.Game.Phase);
            Assert.AreEqual(0, session.Game.Scores[0]);
        }

        [Test]
        public void WhileHeld_KeysAndClicksChangeNothing()
        {
            var session = NewSession(100);
            session.HandleClick(0);
            session.HandleClick(1);
            int cursor = session.Cursor.Index;

            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Down);
            session.HandleInput(InputCommand.Flip);
            session.HandleClick(5);

            Assert.AreEqual(cursor, session.Cursor.Index);
            Assert.AreEqual(1, FaceUpCount(session));
            Assert.AreEqual(CardState.FaceDown, session.Game.States[5]);
            Assert.IsTrue(session.IsSakibareActive);
        }

        [Test]
        public void AfterTheEffect_TheCardTurnsAndIsJudged()
        {
            var session = NewSession(100);
            session.HandleClick(0);
            session.HandleClick(1);

            session.Tick(0.5f);
            Assert.IsTrue(session.IsSakibareActive, "shorter than both effects");
            Assert.AreEqual(CardState.FaceDown, session.Game.States[1]);

            session.Tick(PastEffect - 0.5f);
            Assert.IsFalse(session.IsSakibareActive);
            Assert.AreEqual(CardState.Matched, session.Game.States[0]);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
            Assert.AreEqual(100, session.Game.Scores[0]);
        }

        [Test]
        public void EffectLength_FollowsTheKind()
        {
            foreach (var kind in new[] { SakibareKind.Puchun, SakibareKind.Pokyun })
            {
                var session = NewSession(100);
                session.ForceNextSakibare(kind);
                session.HandleClick(0);
                session.HandleClick(1);
                Assert.AreEqual(kind, session.PendingKind);

                session.Tick(Sakibare.Duration(kind) - 0.05f);
                Assert.IsTrue(session.IsSakibareActive, kind.ToString());
                session.Tick(0.1f);
                Assert.IsFalse(session.IsSakibareActive, kind.ToString());
            }
        }

        [Test]
        public void HeldMiss_BecomesAMissAfterTheEffect()
        {
            var session = NewSession(100);
            session.ForceNextSakibare(SakibareKind.Pokyun);
            session.HandleClick(0);
            session.HandleClick(2); // rank 1 vs rank 2

            Assert.IsTrue(session.IsSakibareActive);
            session.Tick(PastEffect);

            Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);
            Assert.AreEqual(1, session.Game.Misses[0]);
        }

        [Test]
        public void Cpu_DoesNotFlipWhileHeld()
        {
            var session = NewSession(100, PlayerKind.Cpu, PlayerKind.Human);
            session.ForceNextSakibare(SakibareKind.Pokyun);

            session.Tick(0.6f); // first card
            Assert.AreEqual(1, FaceUpCount(session));
            session.Tick(0.6f); // second card → held
            Assert.IsTrue(session.IsSakibareActive);

            session.Tick(0.6f); // a CPU step would be due, but the effect is still running
            Assert.IsTrue(session.IsSakibareActive);
            Assert.AreEqual(1, FaceUpCount(session));

            session.Tick(0.3f);
            Assert.IsFalse(session.IsSakibareActive);
        }

        [Test]
        public void Restart_DropsTheHeldCard()
        {
            var session = NewSession(100);
            session.HandleClick(0);
            session.HandleClick(1);

            session.HandleInput(InputCommand.Restart);

            Assert.IsFalse(session.IsSakibareActive);
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown));
            session.Tick(PastEffect);
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown), "the dropped card must not turn later");
        }

        [Test]
        public void LastSakibare_IsRecorded_AndTheCountSurvivesRestart()
        {
            var session = NewSession(100);
            session.ForceNextSakibare(SakibareKind.Puchun);
            session.HandleClick(0);
            session.HandleClick(1);

            Assert.AreEqual(SakibareKind.Puchun, session.LastSakibareKind);
            Assert.AreEqual(1, session.LastSakibareCard);
            Assert.AreEqual(0, session.LastSakibarePlayer);
            Assert.AreEqual(1, session.SakibareCount);

            session.HandleInput(InputCommand.Restart);
            Assert.AreEqual(1, session.SakibareCount);
        }

        [Test]
        public void AtZero_NothingIsEverHeld()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed: 3, profile: SakibareOnly(0));
            for (int i = 0; i < 20000 && !session.Game.IsFinished; i++)
            {
                session.Tick(0.1f);
                Assert.IsFalse(session.IsSakibareActive);
            }
            Assert.IsTrue(session.Game.IsFinished);
            Assert.AreEqual(0, session.SakibareCount);
        }

        [Test]
        public void AllCpuGame_FinishesWithSakibare()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu }, seed: 8, profile: SakibareOnly(100));
            for (int i = 0; i < 40000 && !session.Game.IsFinished; i++) session.Tick(0.1f);

            Assert.IsTrue(session.Game.IsFinished);
            Assert.That(session.SakibareCount, Is.GreaterThanOrEqualTo(Board.PairCount), "every matching second card fires at 100%");
        }

        static int[] LayoutOf(GameSession session) =>
            Enumerable.Range(0, Board.CardCount).Select(session.Game.CardAt).ToArray();

        [Test]
        public void SakibareDraws_DoNotChangeLayoutsAfterRestart()
        {
            var off = new GameSession(TestLayouts.TwoHumans(), seed: 11, profile: SakibareOnly(0));
            var on = new GameSession(TestLayouts.TwoHumans(), seed: 11, profile: SakibareOnly(100));
            foreach (var session in new[] { off, on })
            {
                session.HandleClick(0);
                session.HandleClick(1);
                session.Tick(PastEffect);
                session.HandleInput(InputCommand.Restart);
            }

            CollectionAssert.AreEqual(LayoutOf(off), LayoutOf(on));
        }

        [Test]
        public void SameSeed_SameSakibare()
        {
            string Run()
            {
                var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed: 21, profile: SakibareOnly(50));
                var log = new System.Text.StringBuilder();
                int seen = 0;
                for (int i = 0; i < 20000 && !session.Game.IsFinished; i++)
                {
                    session.Tick(0.1f);
                    if (session.SakibareCount != seen)
                    {
                        seen = session.SakibareCount;
                        log.Append($"{session.LastSakibareKind}@{session.LastSakibareCard};");
                    }
                }
                return log.ToString();
            }
            Assert.AreEqual(Run(), Run());
        }

        // --- US2: 設定画面と入力の振り分け（FR-S06, FR-S11, 001 FR-021 → S5, S9, S10）。003 でカスタムに置き換え ---

        [Test]
        public void ToggleSettings_OpensAndCloses()
        {
            var session = NewSession(25);
            session.HandleInput(InputCommand.ToggleSettings);
            Assert.IsTrue(session.Settings.IsOpen);
            session.HandleInput(InputCommand.ToggleSettings);
            Assert.IsFalse(session.Settings.IsOpen);
        }

        [Test]
        public void WhileSettingsOpen_KeysDriveTheMenuNotTheBoard()
        {
            var session = NewSession(25);
            session.LoadSettings(CustomMode.Normal, false);
            session.HandleInput(InputCommand.ToggleSettings);

            session.HandleInput(InputCommand.Down);
            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Left);
            session.HandleInput(InputCommand.Flip);
            session.HandleClick(5);

            Assert.AreEqual(0, session.Cursor.Index);
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown));
            Assert.AreEqual(2, session.Settings.Selection);
            Assert.AreEqual(CustomMode.SakibareMode, session.Settings.Mode);
            Assert.AreEqual(50, session.SakibareRate);
        }

        [Test]
        public void SettingsClick_SelectsAnOption_OnlyWhileOpen()
        {
            var session = NewSession(25);
            session.LoadSettings(CustomMode.Normal, false);
            session.HandleSettingsClick(4);
            Assert.AreEqual(CustomMode.Normal, session.Settings.Mode);

            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick(4);
            Assert.AreEqual(CustomMode.Merihari, session.Settings.Mode);
            Assert.AreEqual(10, session.SakibareRate);
        }

        [Test]
        public void Restart_WorksWithSettingsOpen_AndKeepsMenuAndMode()
        {
            var session = NewSession(25);
            session.LoadSettings(CustomMode.SakibareMode, true);
            session.HandleClick(0);
            session.HandleInput(InputCommand.ToggleSettings);

            session.HandleInput(InputCommand.Restart);

            Assert.AreEqual(1, session.RestartCount);
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown));
            Assert.IsTrue(session.Settings.IsOpen);
            Assert.AreEqual(CustomMode.SakibareMode, session.Settings.Mode);
            Assert.IsTrue(session.Settings.ShowExpectation);
            Assert.AreEqual(50, session.SakibareRate);
        }

        [Test]
        public void ChangingTheModeDuringAnEffect_LetsItFinish_AndAppliesFromTheNextSecondCard()
        {
            var session = NewSession(100);
            session.HandleClick(0);
            session.HandleClick(1); // held (match at 100%)
            Assert.IsTrue(session.IsSakibareActive);

            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick(0); // OFF
            session.HandleInput(InputCommand.ToggleSettings);
            Assert.IsTrue(session.IsSakibareActive, "the running effect continues");

            session.Tick(PastEffect);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);

            session.HandleClick(2);
            session.HandleClick(3); // another match, now OFF
            Assert.IsFalse(session.IsSakibareActive);
            Assert.AreEqual(1, session.SakibareCount);
        }
    }
}
