using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // v4: FR-027 → A4 (result panel ranking)
    public class RankingTests
    {
        [Test]
        public void Places_AreByDescendingScore()
        {
            CollectionAssert.AreEqual(new[] { 2, 1, 3 }, Ranking.Places(new[] { 500, 900, 100 }));
        }

        [Test]
        public void TiedScores_ShareAPlace_AndTheNextPlaceIsSkipped()
        {
            CollectionAssert.AreEqual(new[] { 1, 1, 3, 4 }, Ranking.Places(new[] { 700, 700, 300, 0 }));
        }

        [Test]
        public void AllTied_AreAllFirst()
        {
            CollectionAssert.AreEqual(new[] { 1, 1 }, Ranking.Places(new[] { 0, 0 }));
        }

        [Test]
        public void Order_ListsPlayersBestFirst_TiesByPlayerNumber()
        {
            CollectionAssert.AreEqual(new[] { 1, 3, 0, 2 }, Ranking.Order(new[] { 300, 800, 100, 800 }));
        }
    }
}
