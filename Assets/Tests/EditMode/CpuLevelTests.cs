using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 001 v9: FR-016（CPU の記憶の上限）, SC-006（強さの順序）
    public class CpuLevelTests
    {
        [Test]
        public void Capacities_PerLevel()
        {
            Assert.AreEqual(4, CpuLevels.Capacity(CpuLevel.Weak));
            Assert.AreEqual(6, CpuLevels.Capacity(CpuLevel.Normal));
            Assert.AreEqual(int.MaxValue, CpuLevels.Capacity(CpuLevel.Strong));
        }

        static MemoryRules NewGame() =>
            new MemoryRules(new[] { PlayerKind.Human, PlayerKind.Human }, TestLayouts.Adjacent());

        // Reveals two cards of different ranks (indices 2k and 2k+2) and turns them back.
        static void Peek(MemoryRules game, int a, int b)
        {
            game.TryFlip(a);
            game.TryFlip(b);
            game.ResolveMismatch();
        }

        [Test]
        public void Memory_ForgetsTheOldestBeyondItsCapacity()
        {
            var game = NewGame();
            var memory = new CpuMemory(3);
            memory.Attach(game);

            Peek(game, 0, 2);   // seen: 0, 2
            Peek(game, 4, 6);   // seen: 0, 2, 4, 6 → 0 forgotten

            Assert.AreEqual(3, memory.Count);
            Assert.IsFalse(memory.TryGetCard(0, out _));
            Assert.IsTrue(memory.TryGetCard(2, out _));
            Assert.IsTrue(memory.TryGetCard(6, out _));
        }

        [Test]
        public void Memory_SeeingACardAgainMakesItRecent()
        {
            var game = NewGame();
            var memory = new CpuMemory(3);
            memory.Attach(game);

            Peek(game, 0, 2);   // oldest → newest: 0, 2
            Peek(game, 0, 4);   // 0 seen again: 2, 0, 4
            Peek(game, 6, 8);   // +6 drops 2 → 0, 4, 6; +8 drops 0 → 4, 6, 8

            Assert.IsFalse(memory.TryGetCard(2, out _), "2 was the oldest");
            Assert.IsTrue(memory.TryGetCard(4, out _));
            Assert.IsTrue(memory.TryGetCard(8, out _));
        }

        [Test]
        public void Memory_MatchedCardsDoNotUseCapacity()
        {
            var game = NewGame();
            var memory = new CpuMemory(2);
            memory.Attach(game);

            game.TryFlip(0);
            game.TryFlip(1);    // pair 0 matched → both forgotten
            Peek(game, 2, 4);

            Assert.AreEqual(2, memory.Count);
            Assert.IsTrue(memory.TryGetCard(2, out _));
            Assert.IsTrue(memory.TryGetCard(4, out _));
        }

        [Test]
        public void DefaultSession_IsStrong_SoExistingBehaviourIsUnchanged()
        {
            var session = new GameSession(TestLayouts.TwoHumans(), seed: 1);
            Assert.AreEqual(CpuLevel.Strong, session.CpuLevel);
        }

        static double AverageMisses(CpuLevel level)
        {
            int total = 0;
            const int games = 40;
            for (int seed = 1; seed <= games; seed++)
            {
                var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu }, seed, cpuLevel: level);
                for (int i = 0; i < 40000 && !session.Game.IsFinished; i++) session.Tick(0.1f);
                Assert.IsTrue(session.Game.IsFinished, $"{level} seed {seed} did not finish");
                total += session.Game.TotalMisses;
            }
            return (double)total / games;
        }

        [Test]
        public void WeakerLevels_MissMore()
        {
            double weak = AverageMisses(CpuLevel.Weak);
            double normal = AverageMisses(CpuLevel.Normal);
            double strong = AverageMisses(CpuLevel.Strong);
            TestContext.WriteLine($"average misses per game: weak {weak:F1}, normal {normal:F1}, strong {strong:F1}");
            Assert.That(weak, Is.GreaterThan(normal));
            Assert.That(normal, Is.GreaterThan(strong));
        }
    }
}
