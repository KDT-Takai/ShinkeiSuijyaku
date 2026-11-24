using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // FR-016, FR-017 → M7
    public class CpuStrategyTests
    {
        MemoryRules game;
        CpuMemory memory;

        [SetUp]
        public void SetUp()
        {
            game = new MemoryRules(TestLayouts.TwoHumans(), TestLayouts.Adjacent());
            memory = new CpuMemory();
            memory.Attach(game);
        }

        // Shows two cards to everyone, then turns them back (a miss by the current player).
        void Show(int a, int b)
        {
            game.TryFlip(a);
            game.TryFlip(b);
            game.ResolveMismatch();
        }

        [Test]
        public void Memory_RecordsOnlyRevealedCards()
        {
            Show(0, 2);

            Assert.AreEqual(2, memory.Count);
            Assert.IsTrue(memory.TryGetCard(0, out int s0));
            Assert.AreEqual(0, s0);
            Assert.IsTrue(memory.TryGetCard(2, out int s2));
            Assert.AreEqual(1, s2);
            Assert.IsFalse(memory.TryGetCard(1, out _));
        }

        [Test]
        public void Memory_ForgetsMatchedCards()
        {
            game.TryFlip(4);
            game.TryFlip(5);

            Assert.AreEqual(0, memory.Count);
        }

        [Test]
        public void KnownPair_IsMatchedFirst()
        {
            Show(4, 6);   // S3, S4
            Show(5, 8);   // H3, S5 → rank 3 is at 4 and 5

            for (int seed = 1; seed <= 20; seed++)
            {
                int first = CpuStrategy.Choose(game, memory, new DeterministicRandom(seed));
                Assert.That(first, Is.EqualTo(4).Or.EqualTo(5), $"seed {seed}");
            }

            int chosen = CpuStrategy.Choose(game, memory, new DeterministicRandom(1));
            game.TryFlip(chosen);
            int second = CpuStrategy.Choose(game, memory, new DeterministicRandom(1));
            Assert.AreEqual(chosen == 4 ? 5 : 4, second);
        }

        [Test]
        public void PartnerOfFirstCard_IsChosenWhenRemembered()
        {
            Show(6, 0);   // 6 is S4
            game.TryFlip(7);  // H4, partner 6 is remembered

            for (int seed = 1; seed <= 20; seed++)
            {
                Assert.AreEqual(6, CpuStrategy.Choose(game, memory, new DeterministicRandom(seed)));
            }
        }

        [Test]
        public void WithoutKnownPair_ChoosesUnseenFaceDownCard()
        {
            Show(0, 2);
            game.TryFlip(4);
            game.TryFlip(5);  // rank 3 matched

            for (int seed = 1; seed <= 50; seed++)
            {
                int first = CpuStrategy.Choose(game, memory, new DeterministicRandom(seed));
                Assert.That(new[] { 0, 2, 4, 5 }, Has.No.Member(first), $"seed {seed}");
                Assert.AreEqual(CardState.FaceDown, game.States[first]);
            }
        }

        [Test]
        public void UnknownPartner_SecondIsAnotherUnseenCard_NotAPeek()
        {
            // Card 0 (SA) is flipped first; its partners (1, 26, 27) have never been seen.
            game.TryFlip(0);
            var choices = Enumerable.Range(1, 50)
                .Select(seed => CpuStrategy.Choose(game, memory, new DeterministicRandom(seed)))
                .ToArray();

            Assert.That(choices, Has.No.Member(0));
            Assert.That(choices.Distinct().Count(), Is.GreaterThan(1), "CPU must not know where the hidden partner is");
            Assert.That(choices.Count(c => c == 1), Is.LessThan(choices.Length));
        }

        [Test]
        public void Clear_ForgetsEverything()
        {
            Show(0, 2);
            memory.Clear();
            Assert.AreEqual(0, memory.Count);
        }
    }
}
