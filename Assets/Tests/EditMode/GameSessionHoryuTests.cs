using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 003: FR-H01〜FR-H03, FR-H06〜FR-H10, FR-H15, FR-H17 → H1〜H3, H5〜H9, SC-002, SC-005, SC-006
    public class GameSessionHoryuTests
    {
        /// <summary>Hold effect on every second card (no pre-notice), standard colours.</summary>
        static readonly EffectProfile HoryuAlways =
            new EffectProfile(0, 100, 100, CustomModes.StandardHitColors, CustomModes.StandardMissColors);

        static readonly EffectProfile Both =
            new EffectProfile(100, 100, 100, CustomModes.StandardHitColors, CustomModes.StandardMissColors);

        // Adjacent layout: pair k is at indices 2k and 2k+1.
        static GameSession NewSession(EffectProfile profile, params PlayerKind[] players) =>
            new GameSession(players.Length == 0 ? TestLayouts.TwoHumans() : players, seed: 1,
                initialLayout: TestLayouts.Adjacent(), profile: profile);

        static int FaceUpCount(GameSession s) => s.Game.States.Count(x => x == CardState.FaceUp);

        [Test]
        public void NoProfile_IsOff_NoHold()
        {
            var session = new GameSession(TestLayouts.TwoHumans(), seed: 1, initialLayout: TestLayouts.Adjacent());
            session.HandleClick(0);
            session.HandleClick(1);
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(0, session.HoryuCount);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
        }

        [Test]
        public void FirstCard_IsNeverDrawn()
        {
            var session = NewSession(HoryuAlways);
            session.HandleClick(0);
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(0, session.HoryuCount);
        }

        [Test]
        public void Hold_KeepsTheCardFaceDown_AndRisesFromWhite()
        {
            var session = NewSession(HoryuAlways);
            session.ForceNextHoryu(HoryuColor.Gold);
            session.HandleClick(0);
            session.HandleClick(1);

            Assert.IsTrue(session.IsHoryuActive);
            Assert.AreEqual(1, session.HoryuCount);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[1]);
            Assert.AreEqual(-1, session.Game.VisibleCard(1));
            Assert.AreEqual(TurnPhase.AwaitingSecond, session.Game.Phase);
            Assert.AreEqual(HoryuColor.White, session.HoryuColor);

            session.Tick(0.75f);
            Assert.AreEqual(HoryuColor.Purple, session.HoryuColor);
            session.Tick(0.7f);
            Assert.AreEqual(HoryuColor.Red, session.HoryuColor);
            session.Tick(0.7f);
            Assert.AreEqual(HoryuColor.Gold, session.HoryuColor);
            Assert.IsFalse(session.HasLastHoryu, "the final colour is not published before the hold ends");

            session.Tick(0.8f); // total 2.95 ≥ 2.9
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
            Assert.AreEqual(100, session.Game.Scores[0]);
            Assert.IsTrue(session.HasLastHoryu);
            Assert.AreEqual(HoryuColor.Gold, session.LastHoryuColor);
            Assert.AreEqual(1, session.LastHoryuCard);
            Assert.AreEqual(0, session.LastHoryuPlayer);
        }

        [Test]
        public void WhiteHold_StaysWhite_ForItsDuration()
        {
            var session = NewSession(HoryuAlways);
            session.ForceNextHoryu(HoryuColor.White);
            session.HandleClick(0);
            session.HandleClick(2); // miss
            session.Tick(1.1f);
            Assert.IsTrue(session.IsHoryuActive);
            Assert.AreEqual(HoryuColor.White, session.HoryuColor);
            session.Tick(0.15f);
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(TurnPhase.ShowingMismatch, session.Game.Phase);
        }

        [Test]
        public void SakibareThenHold_InThatOrder()
        {
            var session = NewSession(Both);
            session.ForceNextSakibare(SakibareKind.Puchun);
            session.ForceNextHoryu(HoryuColor.Purple);
            session.HandleClick(0);
            session.HandleClick(1);

            Assert.IsTrue(session.IsSakibareActive);
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(0, session.HoryuCount, "the hold has not started yet");

            session.Tick(1.05f); // past the 1.0 s Puchun
            Assert.IsFalse(session.IsSakibareActive);
            Assert.IsTrue(session.IsHoryuActive);
            Assert.AreEqual(1, session.HoryuCount);
            Assert.AreEqual(CardState.FaceDown, session.Game.States[1]);

            session.Tick(1.55f); // past 1.0 + 1.5 = 2.5 total
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
        }

        [Test]
        public void WhileHeld_KeysAndClicksChangeNothing_AndCpuWaits()
        {
            var session = NewSession(HoryuAlways, PlayerKind.Cpu, PlayerKind.Human);
            session.ForceNextHoryu(HoryuColor.Gekiatsu);
            session.Tick(0.6f); // first card
            session.Tick(0.6f); // second → held
            Assert.IsTrue(session.IsHoryuActive);

            session.HandleInput(InputCommand.Right);
            session.HandleInput(InputCommand.Flip);
            session.HandleClick(20);
            session.Tick(1.5f);
            Assert.IsTrue(session.IsHoryuActive);
            Assert.AreEqual(1, FaceUpCount(session));
            Assert.AreEqual(0, session.Cursor.Index);

            session.Tick(2.2f); // 3.7 ≥ 3.6
            Assert.IsFalse(session.IsHoryuActive);
        }

        [Test]
        public void Restart_DropsTheHold_AndKeepsTheCount()
        {
            var session = NewSession(HoryuAlways);
            session.HandleClick(0);
            session.HandleClick(1);
            Assert.IsTrue(session.IsHoryuActive);

            session.HandleInput(InputCommand.Restart);
            Assert.IsFalse(session.IsHoryuActive);
            session.Tick(4f);
            Assert.That(session.Game.States, Is.All.EqualTo(CardState.FaceDown));
            Assert.AreEqual(1, session.HoryuCount);
        }

        [Test]
        public void Off_AllCpuGame_NoSakibareNoHold()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed: 3, profile: CustomModes.Profile(CustomMode.Off));
            for (int i = 0; i < 20000 && !session.Game.IsFinished; i++) session.Tick(0.1f);
            Assert.IsTrue(session.Game.IsFinished);
            Assert.AreEqual(0, session.SakibareCount);
            Assert.AreEqual(0, session.HoryuCount);
        }

        [Test]
        public void Normal_AllCpuGame_Finishes_WithSomeHolds()
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu }, seed: 8, profile: CustomModes.Profile(CustomMode.Normal));
            for (int i = 0; i < 60000 && !session.Game.IsFinished; i++) session.Tick(0.1f);
            Assert.IsTrue(session.Game.IsFinished);
            Assert.That(session.HoryuCount, Is.GreaterThan(0));
        }

        static int[] LayoutOf(GameSession s) => Enumerable.Range(0, Board.CardCount).Select(s.Game.CardAt).ToArray();

        [Test]
        public void HoldDraws_DoNotChangeLayoutsOrSakibare()
        {
            var sakibareOnly = new EffectProfile(50, 0, 0, CustomModes.StandardHitColors, CustomModes.StandardMissColors);
            var withHolds = new EffectProfile(50, 100, 100, CustomModes.StandardHitColors, CustomModes.StandardMissColors);
            string Run(EffectProfile p, out int[] layoutAfterRestart)
            {
                var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed: 21, profile: p);
                var log = new System.Text.StringBuilder();
                int seen = 0;
                for (int i = 0; i < 40000 && !session.Game.IsFinished; i++)
                {
                    session.Tick(0.1f);
                    if (session.SakibareCount != seen)
                    {
                        seen = session.SakibareCount;
                        log.Append($"{session.LastSakibareKind}@{session.LastSakibareCard};");
                    }
                }
                session.HandleInput(InputCommand.Restart);
                layoutAfterRestart = LayoutOf(session);
                return log.ToString();
            }
            string a = Run(sakibareOnly, out var layoutA);
            string b = Run(withHolds, out var layoutB);
            Assert.AreEqual(a, b, "pre-notice results must not depend on hold draws");
            CollectionAssert.AreEqual(layoutA, layoutB);
        }

        // --- US2: カスタムの切り替え（FR-H15, FR-H17） ---

        [Test]
        public void ConfirmingAMode_SwitchesTheProfile()
        {
            var session = NewSession(HoryuAlways);
            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick((int)CustomMode.SakiyomiChance);
            Assert.AreEqual(CustomMode.SakiyomiChance, session.Settings.Mode);
            Assert.AreEqual(30, session.Profile.HoryuHitRate);
            Assert.AreEqual(3, session.Profile.HoryuMissRate);
        }

        [Test]
        public void ConfirmingOff_StopsEverything()
        {
            var session = NewSession(Both);
            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick((int)CustomMode.Off);
            session.HandleInput(InputCommand.ToggleSettings);

            session.HandleClick(0);
            session.HandleClick(1);
            Assert.IsFalse(session.IsSakibareActive);
            Assert.IsFalse(session.IsHoryuActive);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);
        }

        [Test]
        public void TogglingExpectation_DoesNotChangeTheProfile()
        {
            var session = NewSession(HoryuAlways);
            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick(SettingsMenu.ExpectationRow);
            Assert.IsTrue(session.Settings.ShowExpectation);
            Assert.AreSame(HoryuAlways, session.Profile);
        }

        [Test]
        public void LoadSettings_AppliesModeAndDisplay_AndRestartKeepsThem()
        {
            var session = NewSession(HoryuAlways);
            session.LoadSettings(CustomMode.Merihari, true);
            Assert.AreEqual(CustomMode.Merihari, session.Settings.Mode);
            Assert.AreEqual(10, session.SakibareRate);

            session.HandleInput(InputCommand.Restart);
            Assert.AreEqual(CustomMode.Merihari, session.Settings.Mode);
            Assert.IsTrue(session.Settings.ShowExpectation);
        }

        [Test]
        public void ChangingModeDuringAHold_LetsItFinish()
        {
            var session = NewSession(HoryuAlways);
            session.ForceNextHoryu(HoryuColor.Red);
            session.HandleClick(0);
            session.HandleClick(1);
            session.HandleInput(InputCommand.ToggleSettings);
            session.HandleSettingsClick((int)CustomMode.Off);
            session.HandleInput(InputCommand.ToggleSettings);

            Assert.IsTrue(session.IsHoryuActive);
            session.Tick(2.3f);
            Assert.AreEqual(CardState.Matched, session.Game.States[1]);

            session.HandleClick(2);
            session.HandleClick(3);
            Assert.IsFalse(session.IsHoryuActive);
        }
    }
}
