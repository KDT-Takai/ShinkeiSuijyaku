using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // v5: FR-028 (score count-up), FR-030 (procedural card art)
    public class ArtMathTests
    {
        // A 100 x 140 rectangle centred on the origin with corner radius 10.
        static float Cover(float x, float y) => ArtMath.RoundedRectCoverage(x, y, 100f, 140f, 10f);

        [Test]
        public void Coverage_IsOneInside()
        {
            Assert.AreEqual(1f, Cover(0f, 0f), 1e-4);
            Assert.AreEqual(1f, Cover(45f, 60f), 1e-4);
        }

        [Test]
        public void Coverage_IsZeroOutside()
        {
            Assert.AreEqual(0f, Cover(60f, 0f), 1e-4);
            Assert.AreEqual(0f, Cover(0f, 80f), 1e-4);
        }

        [Test]
        public void Coverage_IsAboutHalfOnTheStraightEdge()
        {
            Assert.AreEqual(0.5f, Cover(50f, 0f), 0.05);
        }

        [Test]
        public void Coverage_IsZeroJustInsideTheSquareCorner_BecauseTheCornerIsRounded()
        {
            Assert.AreEqual(0f, Cover(49.5f, 69.5f), 1e-4);
            Assert.AreEqual(1f, Cover(38f, 58f), 1e-4);
        }

        [Test]
        public void CountUp_StartsAtFrom_EndsAtTo()
        {
            Assert.AreEqual(90, ArtMath.CountUp(90, 190, 0f));
            Assert.AreEqual(190, ArtMath.CountUp(90, 190, 1f));
            Assert.AreEqual(190, ArtMath.CountUp(90, 190, 2f));
        }

        [Test]
        public void CountUp_MovesMonotonically_InBothDirections()
        {
            int last = 0;
            for (int i = 0; i <= 20; i++)
            {
                int v = ArtMath.CountUp(0, 100, i / 20f);
                Assert.That(v, Is.GreaterThanOrEqualTo(last));
                last = v;
            }

            last = 100;
            for (int i = 0; i <= 20; i++)
            {
                int v = ArtMath.CountUp(100, 90, i / 20f);
                Assert.That(v, Is.LessThanOrEqualTo(last));
                Assert.That(v, Is.InRange(90, 100));
                last = v;
            }
        }
    }
}
