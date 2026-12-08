using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 006: FR-P24〜FR-P26, research R5 → SC-003, SC-004
    public class PokerSessionTests
    {
        static PokerSession Solo(params string[] first) =>
            new PokerSession(new[] { PlayerKind.Human }, seed: 1, initialLayout: PokerLayouts.Starting(first));

        [Test]
        public void SpaceFlipsTheCursorCard_EnterCalls()
        {
            var s = Solo("S5", "H5");
            s.HandleInput(InputCommand.Flip);
            s.HandleInput(InputCommand.Right);
            s.HandleInput(InputCommand.Flip);
            CollectionAssert.AreEqual(new[] { 0, 1 }, s.Game.TurnCards);
            s.HandleInput(InputCommand.Call);
            Assert.AreEqual(100, s.Game.Scores[0]);
        }

        [Test]
        public void ClickFlips()
        {
            var s = Solo("S5", "H6", "D7", "C8", "S9", "H5");
            s.HandleClick(5);
            Assert.AreEqual(5, s.Cursor.Index);
            Assert.AreEqual(CardState.FaceUp, s.Game.States[5]);
        }

        [Test]
        public void Bust_TurnsBackAfterTheDelay_AndBlocksInputMeanwhile()
        {
            var s = Solo("S5", "H6", "D7");
            s.HandleClick(0);
            s.HandleClick(1);
            s.HandleInput(InputCommand.Call);
            Assert.AreEqual(PokerPhase.ShowingBust, s.Game.Phase);
            s.HandleClick(2);
            Assert.AreEqual(CardState.FaceDown, s.Game.States[2], "no input while the bust is shown");
            s.Tick(PokerSession.BustDelay * 0.5f);
            Assert.AreEqual(PokerPhase.ShowingBust, s.Game.Phase);
            s.Tick(PokerSession.BustDelay * 0.6f);
            Assert.AreEqual(PokerPhase.Flipping, s.Game.Phase);
            Assert.AreEqual(CardState.FaceDown, s.Game.States[0]);
        }

        [Test]
        public void Restart_NewTable()
        {
            var s = Solo("S5", "H5");
            s.HandleClick(0);
            s.HandleClick(1);
            s.HandleInput(InputCommand.Call);
            s.HandleInput(InputCommand.Restart);
            Assert.AreEqual(1, s.RestartCount);
            Assert.AreEqual(0, s.Game.Scores[0]);
            Assert.AreEqual(PokerRules.SoloBursts, s.Game.BurstsLeft);
            Assert.AreEqual(0, s.Cursor.Index);
        }

        [Test]
        public void SameSeed_SameTable()
        {
            var a = new PokerSession(new[] { PlayerKind.Human }, seed: 99);
            var b = new PokerSession(new[] { PlayerKind.Human }, seed: 99);
            for (int i = 0; i < Board.CardCount; i++) Assert.AreEqual(a.Game.CardAt(i), b.Game.CardAt(i));
        }

        [Test]
        public void CpuTurn_IgnoresHumanInput_AndPlaysByItself()
        {
            var s = new PokerSession(new[] { PlayerKind.Cpu, PlayerKind.Human }, seed: 3);
            s.HandleInput(InputCommand.Flip);
            Assert.AreEqual(0, s.Game.TurnCards.Count);
            s.Tick(PokerSession.CpuStepInterval);
            Assert.AreEqual(1, s.Game.TurnCards.Count);
        }

        static string PlayAllCpu(int seed, CpuLevel level, float step, int players = 3)
        {
            var kinds = new PlayerKind[players];
            for (int i = 0; i < players; i++) kinds[i] = PlayerKind.Cpu;
            var s = new PokerSession(kinds, seed, cpuLevel: level);
            for (int i = 0; i < 400000 && !s.Game.IsFinished; i++) s.Tick(step);
            Assert.IsTrue(s.Game.IsFinished, $"seed {seed} {level} finishes");
            return $"winners {string.Join(",", s.Game.Winners)} scores {string.Join(",", s.Game.Scores)} hands {string.Join(",", s.Game.Hands)}";
        }

        [Test]
        public void AllCpu_PlaysToTheEnd([Values(1, 2, 3, 4, 5)] int seed, [Values(CpuLevel.Weak, CpuLevel.Normal, CpuLevel.Strong)] CpuLevel level)
        {
            PlayAllCpu(seed, level, 0.1f);
        }

        [Test]
        public void FourTimesTheStep_SameResult()
        {
            Assert.AreEqual(PlayAllCpu(17, CpuLevel.Normal, 0.1f), PlayAllCpu(17, CpuLevel.Normal, 0.4f));
        }

        [Test]
        public void CpuSolo_PlaysToTheEnd()
        {
            PlayAllCpu(8, CpuLevel.Normal, 0.1f, players: 1);
        }
    }
}
