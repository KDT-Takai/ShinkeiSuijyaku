using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 004: FR-T04〜FR-T06 → T2, T4
    public class MatchSetupTests
    {
        [Test]
        public void Defaults()
        {
            var s = new MatchSetup();
            Assert.AreEqual(2, s.PlayerCount);
            CollectionAssert.AreEqual(new[] { PlayerKind.Human, PlayerKind.Cpu }, s.Players());
            Assert.AreEqual(PlayerKind.Cpu, s.Seat(2));
            Assert.AreEqual(PlayerKind.Cpu, s.Seat(3));
            Assert.AreEqual(CpuLevel.Normal, s.CpuLevel);
            Assert.AreEqual(1, s.SpectateSpeed);
        }

        [Test]
        public void PlayerCount_StaysBetween2And4()
        {
            var s = new MatchSetup();
            s.ChangeCount(-1);
            Assert.AreEqual(2, s.PlayerCount);
            s.ChangeCount(1); s.ChangeCount(1); s.ChangeCount(1);
            Assert.AreEqual(4, s.PlayerCount);
            Assert.AreEqual(4, s.Players().Length);
        }

        [Test]
        public void AllCpu_LooksOnlyAtSeatsInUse()
        {
            var s = new MatchSetup();          // H, C (, C, C unused)
            Assert.IsFalse(s.AllCpu);
            s.ToggleSeat(0);                   // C, C
            Assert.IsTrue(s.AllCpu);
            s.ToggleSeat(3);                   // seat 4 unused → still all CPU
            Assert.IsTrue(s.AllCpu);
            s.ChangeCount(2);                  // 4 players: C, C, C, H
            Assert.IsFalse(s.AllCpu);
        }

        [Test]
        public void EffectiveSpeed_OnlyWhenAllCpu()
        {
            var s = new MatchSetup();
            s.ChangeSpeed(1); s.ChangeSpeed(1);
            Assert.AreEqual(4, s.SpectateSpeed);
            Assert.AreEqual(1, s.EffectiveSpeed, "a human is playing");
            s.ToggleSeat(0);
            Assert.AreEqual(4, s.EffectiveSpeed);
            s.ChangeSpeed(1);
            Assert.AreEqual(4, s.SpectateSpeed, "stops at the end");
            s.ChangeSpeed(-1);
            Assert.AreEqual(2, s.SpectateSpeed);
        }

        [Test]
        public void Level_ChangesAndStops()
        {
            var s = new MatchSetup();
            s.ChangeLevel(1);
            Assert.AreEqual(CpuLevel.Strong, s.CpuLevel);
            s.ChangeLevel(1);
            Assert.AreEqual(CpuLevel.Strong, s.CpuLevel);
            s.ChangeLevel(-1); s.ChangeLevel(-1); s.ChangeLevel(-1);
            Assert.AreEqual(CpuLevel.Weak, s.CpuLevel);
        }

        [Test]
        public void Serialize_RoundTrips()
        {
            var s = new MatchSetup();
            s.ChangeCount(1);
            s.ToggleSeat(0);
            s.ChangeLevel(-1);
            s.ChangeSpeed(1);
            string text = s.Serialize();
            Assert.AreEqual("3|C,C,C,C|0|2", text);

            var back = MatchSetup.Parse(text);
            Assert.AreEqual(3, back.PlayerCount);
            Assert.IsTrue(back.AllCpu);
            Assert.AreEqual(CpuLevel.Weak, back.CpuLevel);
            Assert.AreEqual(2, back.SpectateSpeed);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("9|H,C|1|1")]
        [TestCase("3|H,X,C,C|1|1")]
        [TestCase("3|H,C,C,C|7|1")]
        [TestCase("3|H,C,C,C|1|3")]
        public void Parse_BrokenText_GivesDefaults(string text)
        {
            var s = MatchSetup.Parse(text);
            Assert.AreEqual(new MatchSetup().Serialize(), s.Serialize());
        }

        // --- 006 ポーカー衰弱: one player is the solo mode (FR-P02, FR-P03) ---

        [Test]
        public void Poker_OnePlayer_IsAHumanAlone()
        {
            var s = new MatchSetup(1);
            Assert.AreEqual(1, s.PlayerCount);
            Assert.IsTrue(s.Solo);
            s.ToggleSeat(0);
            CollectionAssert.AreEqual(new[] { PlayerKind.Human }, s.Players());
            Assert.IsFalse(s.AllCpu);
            Assert.AreEqual(1, s.EffectiveSpeed);
        }

        [Test]
        public void Poker_ParseKeepsOnePlayer_ClassicRejectsIt()
        {
            var s = new MatchSetup(1);
            Assert.AreEqual(1, MatchSetup.Parse(s.Serialize(), 1).PlayerCount);
            Assert.AreEqual(2, MatchSetup.Parse(s.Serialize()).PlayerCount, "classic falls back to its default");
        }
    }
}
