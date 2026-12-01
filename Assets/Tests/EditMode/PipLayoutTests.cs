using System;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // Card faces show as many suit marks as the rank, placed like a real deck.
    public class PipLayoutTests
    {
        [Test]
        public void NumberCards_HaveOnePipPerRank()
        {
            for (int rank = 1; rank <= 10; rank++)
            {
                Assert.AreEqual(rank, PipLayout.For(rank).Length, $"rank {rank}");
            }
        }

        [Test]
        public void FaceCards_HaveNoPips()
        {
            for (int rank = 11; rank <= 13; rank++)
            {
                Assert.AreEqual(0, PipLayout.For(rank).Length, $"rank {rank}");
            }
        }

        [Test]
        public void Pips_StayInsideTheUnitBox_AndDoNotOverlap()
        {
            for (int rank = 1; rank <= 10; rank++)
            {
                var pips = PipLayout.For(rank);
                foreach (var p in pips)
                {
                    Assert.That(Math.Abs(p.X), Is.LessThanOrEqualTo(1f), $"rank {rank}");
                    Assert.That(Math.Abs(p.Y), Is.LessThanOrEqualTo(1f), $"rank {rank}");
                }
                for (int i = 0; i < pips.Length; i++)
                for (int j = i + 1; j < pips.Length; j++)
                {
                    bool same = pips[i].X == pips[j].X && Math.Abs(pips[i].Y - pips[j].Y) < 0.3f;
                    Assert.IsFalse(same, $"rank {rank}: pips {i} and {j} overlap");
                }
            }
        }

        [Test]
        public void PipsBelowTheMiddle_AreUpsideDown()
        {
            for (int rank = 1; rank <= 10; rank++)
            {
                foreach (var p in PipLayout.For(rank))
                {
                    Assert.AreEqual(p.Y < 0f, p.Flipped, $"rank {rank} at y={p.Y}");
                }
            }
        }

        [Test]
        public void Layouts_AreLeftRightSymmetric()
        {
            for (int rank = 1; rank <= 10; rank++)
            {
                var pips = PipLayout.For(rank);
                foreach (var p in pips)
                {
                    Assert.IsTrue(pips.Any(q => q.X == -p.X && q.Y == p.Y), $"rank {rank}: no mirror for ({p.X}, {p.Y})");
                }
            }
        }

        [Test]
        public void Ace_IsOneCentrePip()
        {
            var pips = PipLayout.For(1);
            Assert.AreEqual(0f, pips[0].X);
            Assert.AreEqual(0f, pips[0].Y);
        }
    }
}
