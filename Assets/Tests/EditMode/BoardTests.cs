using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // FR-001, FR-002, FR-003, FR-004 → M1, M11 (v3: 52 playing cards, 13x4)
    public class BoardTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var a = new DeterministicRandom(42);
            var b = new DeterministicRandom(42);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.Next(1000), b.Next(1000));
            }
        }

        [Test]
        public void Next_StaysWithinRange()
        {
            var rng = new DeterministicRandom(0);
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(rng.Next(52), Is.InRange(0, 51));
            }
        }

        [Test]
        public void BoardIs13ColumnsBy4Rows_52Cards_26Pairs()
        {
            Assert.AreEqual(13, Board.Columns);
            Assert.AreEqual(4, Board.Rows);
            Assert.AreEqual(52, Board.CardCount);
            Assert.AreEqual(26, Board.PairCount);
        }

        [Test]
        public void Shuffle_ContainsEachOf52CardsExactlyOnce()
        {
            int[] layout = Board.Shuffle(new DeterministicRandom(7));

            Assert.AreEqual(52, layout.Length);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 52), layout);
        }

        [Test]
        public void Shuffle_HasFourCardsOfEachRank()
        {
            int[] layout = Board.Shuffle(new DeterministicRandom(7));

            for (int rank = 1; rank <= 13; rank++)
            {
                Assert.AreEqual(4, layout.Count(id => Card.Rank(id) == rank), $"rank {rank}");
            }
        }

        [Test]
        public void Shuffle_SameSeed_ProducesSameLayout()
        {
            CollectionAssert.AreEqual(
                Board.Shuffle(new DeterministicRandom(123)),
                Board.Shuffle(new DeterministicRandom(123)));
        }

        [Test]
        public void Shuffle_DifferentSeeds_ProduceDifferentLayouts()
        {
            CollectionAssert.AreNotEqual(
                Board.Shuffle(new DeterministicRandom(1)),
                Board.Shuffle(new DeterministicRandom(2)));
        }

        [TestCase(0, 1, 0)]     // SA
        [TestCase(1, 10, 22)]   // H10
        [TestCase(2, 13, 38)]   // DK
        [TestCase(3, 7, 45)]    // C7
        public void CardId_EncodesSuitAndRank(int suit, int rank, int id)
        {
            Assert.AreEqual(id, Card.Id(suit, rank));
            Assert.AreEqual(suit, Card.Suit(id));
            Assert.AreEqual(rank, Card.Rank(id));
        }

        [TestCase(0, "SA")]
        [TestCase(22, "H10")]
        [TestCase(38, "DK")]
        [TestCase(45, "C7")]
        [TestCase(10, "SJ")]
        [TestCase(24, "HQ")]
        public void CardCode_IsSuitLetterPlusRank(int id, string code)
        {
            Assert.AreEqual(code, Card.Code(id));
        }

        [Test]
        public void SameRank_IsAPair_RegardlessOfSuit()
        {
            Assert.IsTrue(Card.IsPair(Card.Id(0, 5), Card.Id(1, 5)));
            Assert.IsTrue(Card.IsPair(Card.Id(2, 12), Card.Id(3, 12)));
            Assert.IsFalse(Card.IsPair(Card.Id(0, 5), Card.Id(0, 6)));
        }
    }
}
