using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 002: FR-S02, FR-S04, FR-S07, FR-S10, FR-S12 → S1〜S3, S6, S8, S10, SC-003
    public class SakibareTests
    {
        // --- 外れ率（003 で％の選択肢は「カスタム」に置き換えたため、選択肢のテストは削除） ---

        [Test]
        public void MissRate_IsOneFifthOfTheRate()
        {
            CollectionAssert.AreEqual(new[] { 0, 2, 5, 10, 20 }, new[] { 0, 10, 25, 50, 100 }.Select(SakibareRates.MissRate).ToArray());
        }

        // --- 抽選（T004） ---

        [Test]
        public void Draw_AtZero_IsAlwaysNone_AndDoesNotConsumeRandom()
        {
            var rng = new DeterministicRandom(5);
            var reference = new DeterministicRandom(5);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(SakibareKind.None, Sakibare.Draw(true, 0, rng));
                Assert.AreEqual(SakibareKind.None, Sakibare.Draw(false, 0, rng));
            }
            Assert.AreEqual(reference.Next(1000), rng.Next(1000));
        }

        [Test]
        public void Draw_AtHundred_OnAMatch_AlwaysFires()
        {
            var rng = new DeterministicRandom(9);
            for (int i = 0; i < 200; i++)
            {
                Assert.AreNotEqual(SakibareKind.None, Sakibare.Draw(true, 100, rng));
            }
        }

        [TestCase(25, true, 25)]
        [TestCase(50, true, 50)]
        [TestCase(100, false, 20)]
        [TestCase(50, false, 10)]
        public void Draw_FiresAtTheExpectedRate(int rate, bool wouldMatch, int expectedPercent)
        {
            var rng = new DeterministicRandom(12345);
            const int draws = 1000;
            int fired = Enumerable.Range(0, draws).Count(_ => Sakibare.Draw(wouldMatch, rate, rng) != SakibareKind.None);
            Assert.That(fired * 100.0 / draws, Is.InRange(expectedPercent - 5.0, expectedPercent + 5.0));
        }

        [Test]
        public void Draw_PicksPuchunAndPokyunAboutEqually()
        {
            var rng = new DeterministicRandom(77);
            var kinds = Enumerable.Range(0, 1000).Select(_ => Sakibare.Draw(true, 100, rng)).ToList();
            int puchun = kinds.Count(k => k == SakibareKind.Puchun);
            int pokyun = kinds.Count(k => k == SakibareKind.Pokyun);
            Assert.AreEqual(1000, puchun + pokyun);
            Assert.That(puchun, Is.InRange(400, 600));
        }

        [TestCase(10)]
        [TestCase(25)]
        public void Draw_AtLowRates_StillPicksPuchunAndPokyunAboutEqually(int rate)
        {
            var rng = new DeterministicRandom(31);
            var fired = Enumerable.Range(0, 40000).Select(_ => Sakibare.Draw(true, rate, rng)).Where(k => k != SakibareKind.None).ToList();
            double puchun = fired.Count(k => k == SakibareKind.Puchun) * 100.0 / fired.Count;
            Assert.That(puchun, Is.InRange(45.0, 55.0));
        }

        [Test]
        public void Draw_IsReproducibleWithTheSameSeed()
        {
            List<SakibareKind> Run()
            {
                var rng = new DeterministicRandom(2024);
                return Enumerable.Range(0, 300).Select(i => Sakibare.Draw(i % 3 == 0, 50, rng)).ToList();
            }
            CollectionAssert.AreEqual(Run(), Run());
        }

        [Test]
        public void Duration_PerKind()
        {
            Assert.AreEqual(1.0f, Sakibare.Duration(SakibareKind.Puchun), 1e-6);
            Assert.AreEqual(0.8f, Sakibare.Duration(SakibareKind.Pokyun), 1e-6);
            Assert.AreEqual(0f, Sakibare.Duration(SakibareKind.None), 1e-6);
        }
    }
}
