using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 008 FR-T13〜FR-T15 → T7・T9、SC-003・SC-004
    public class ThirteenCpuTests
    {
        // Indices in TestLayouts.Adjacent: 2k and 2k+1 hold rank k+1.
        const int A = 0, Two = 2, Five = 8, Six = 10, Seven = 12, Nine = 16, Q = 22, K = 24;

        MemoryRules game;
        CpuMemory memory;

        [SetUp]
        public void SetUp()
        {
            game = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent(), PairRule.SumThirteen);
            memory = new CpuMemory();
            memory.Attach(game);
        }

        // Shows two cards to everyone as a miss, then turns them back.
        void Show(int a, int b)
        {
            game.TryFlip(a);
            Assert.AreEqual(FlipResult.Mismatch, game.TryFlip(b));
            game.ResolveMismatch();
        }

        static int Choose(MemoryRules g, CpuMemory m, int seed) => CpuStrategy.Choose(g, m, new DeterministicRandom(seed));

        [Test]
        public void First_PrefersAKnownThirteenPair()
        {
            Show(Nine, Five);
            Show(A, Two);
            Show(Q, Six);   // A (0) and Q (22) are both known: a 13 pair

            for (int seed = 1; seed <= 20; seed++)
            {
                int first = Choose(game, memory, seed);
                Assert.That(first, Is.EqualTo(A).Or.EqualTo(Q), $"seed {seed}");
            }
        }

        [Test]
        public void First_KnownPair_PicksTheLowerPosition()
        {
            Show(Q, Five);
            Show(A, Nine);

            Assert.AreEqual(A, Choose(game, memory, 3));
        }

        [Test]
        public void First_WithoutKnownPair_PicksAnUnseenCard()
        {
            Show(Nine, Five);

            for (int seed = 1; seed <= 20; seed++)
            {
                int first = Choose(game, memory, seed);
                Assert.AreNotEqual(Nine, first);
                Assert.AreNotEqual(Five, first);
                Assert.AreEqual(CardState.FaceDown, game.States[first]);
            }
        }

        [Test]
        public void Second_PrefersARememberedComplement()
        {
            Show(Six, Nine);   // 6 known at 10
            game.TryFlip(Seven);

            for (int seed = 1; seed <= 20; seed++)
            {
                Assert.AreEqual(Six, Choose(game, memory, seed), $"seed {seed}");
            }
        }

        [Test]
        public void Second_WithoutComplement_PicksAnUnseenCard_NotTheSameNumber()
        {
            Show(Seven + 1, Nine);   // another 7 at 13, a 9
            game.TryFlip(Seven);

            for (int seed = 1; seed <= 20; seed++)
            {
                int second = Choose(game, memory, seed);
                Assert.AreNotEqual(Seven, second);
                Assert.AreNotEqual(Seven + 1, second, "a remembered 7 does not add up to 13");
                Assert.AreNotEqual(Nine, second);
                Assert.AreEqual(CardState.FaceDown, game.States[second]);
            }
        }

        [Test]
        public void TakenKing_IsNeverRemembered()
        {
            // Any king that turns face up is taken at once, so a "remembered king" on the board never exists.
            game.TryFlip(Nine);
            game.TryFlip(K);
            Assert.IsFalse(memory.TryGetCard(K, out _));
            Assert.IsTrue(memory.TryGetCard(Nine, out _), "the returned first card stays in memory");
        }

        static string Play(int players, CpuLevel level, int seed, float step)
        {
            var session = new GameSession(Enumerable.Repeat(PlayerKind.Cpu, players).ToArray(), seed, cpuLevel: level,
                pairRule: PairRule.SumThirteen);
            for (int i = 0; i < 400000 && !session.Game.IsFinished; i++) session.Tick(step);
            Assert.IsTrue(session.Game.IsFinished, $"{players}P {level} seed {seed}");
            Assert.IsTrue(session.Game.States.All(s => s == CardState.Matched));
            Assert.IsNotEmpty(session.Game.Winners);
            return $"winners {string.Join(",", session.Game.Winners)} scores {string.Join(",", session.Game.Scores)}";
        }

        [Test]
        public void AllCpu_PlaysToTheEnd([Values(2, 3, 4)] int players,
            [Values(CpuLevel.Weak, CpuLevel.Normal, CpuLevel.Strong)] CpuLevel level)
        {
            for (int seed = 1; seed <= 5; seed++) Play(players, level, seed, 0.1f);
        }

        [Test]
        public void AllCpu_FasterSpectating_SameResult()
        {
            Assert.AreEqual(Play(3, CpuLevel.Normal, 17, 0.1f), Play(3, CpuLevel.Normal, 17, 0.4f));
        }
    }
}
