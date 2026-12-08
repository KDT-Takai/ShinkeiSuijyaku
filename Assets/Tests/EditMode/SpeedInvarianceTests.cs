using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 004: FR-T05 → SC-003 — spectating faster only changes the time step, never the result.
    public class SpeedInvarianceTests
    {
        static string Play(float step, FlipBackSpeed speed)
        {
            var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu }, seed: 17,
                cpuLevel: CpuLevel.Normal);
            session.UseSettings(new SettingsMenu(speed));
            for (int i = 0; i < 200000 && !session.Game.IsFinished; i++) session.Tick(step);
            Assert.IsTrue(session.Game.IsFinished);
            return $"winners {string.Join(",", session.Game.Winners)} scores {string.Join(",", session.Game.Scores)} misses {string.Join(",", session.Game.Misses)}";
        }

        [TestCase(FlipBackSpeed.Fast)]
        [TestCase(FlipBackSpeed.Normal)]
        [TestCase(FlipBackSpeed.Slow)]
        public void FourTimesTheStep_SameResult(FlipBackSpeed speed)
        {
            Assert.AreEqual(Play(0.1f, speed), Play(0.4f, speed));
        }
    }
}
