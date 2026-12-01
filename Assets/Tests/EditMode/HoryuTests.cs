using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 003: FR-H02〜FR-H05, FR-H09 → H2, H4, SC-003, SC-004, SC-007
    public class HoryuTests
    {
        const int Draws = 5000;

        [Test]
        public void ZeroRate_NeverFires_AndDoesNotConsumeRandom()
        {
            var rng = new DeterministicRandom(4);
            var reference = new DeterministicRandom(4);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsNull(Horyu.Draw(true, EffectProfile.Off, rng));
                Assert.IsNull(Horyu.Draw(false, EffectProfile.Off, rng));
            }
            Assert.AreEqual(reference.Next(1000), rng.Next(1000));
        }

        [TestCase(CustomMode.Normal, true)]
        [TestCase(CustomMode.Normal, false)]
        [TestCase(CustomMode.SakiyomiChance, true)]
        [TestCase(CustomMode.SakiyomiChance, false)]
        [TestCase(CustomMode.Merihari, true)]
        [TestCase(CustomMode.Merihari, false)]
        public void Draw_FollowsTheProfileTables(CustomMode mode, bool wouldMatch)
        {
            var profile = CustomModes.Profile(mode);
            int expectedFire = wouldMatch ? profile.HoryuHitRate : profile.HoryuMissRate;
            // Enough draws for about 4000 holds even at the rare miss rates (3%).
            int draws = System.Math.Max(Draws, 400000 / expectedFire);
            var rng = new DeterministicRandom(2026 + (int)mode * 7 + (wouldMatch ? 1 : 0));
            var results = Enumerable.Range(0, draws).Select(_ => Horyu.Draw(wouldMatch, profile, rng)).ToList();
            var fired = results.Where(r => r.HasValue).Select(r => r.Value).ToList();

            double firePercent = fired.Count * 100.0 / draws;
            Assert.That(firePercent, Is.InRange(expectedFire - 5.0, expectedFire + 5.0), "fire rate");

            var table = wouldMatch ? profile.HitColors : profile.MissColors;
            for (int c = 0; c < 5; c++)
            {
                double share = fired.Count(k => (int)k == c) * 100.0 / fired.Count;
                double expected = table[c] / 10.0;
                Assert.That(share, Is.InRange(expected - 5.0, expected + 5.0), $"colour {(HoryuColor)c}");
            }
        }

        [Test]
        public void Merihari_NeverShowsGekiatsuOnAMiss()
        {
            var rng = new DeterministicRandom(99);
            var profile = CustomModes.Profile(CustomMode.Merihari);
            for (int i = 0; i < 20000; i++)
            {
                Assert.AreNotEqual(HoryuColor.Gekiatsu, Horyu.Draw(false, profile, rng));
            }
        }

        [TestCase(10)]
        [TestCase(30)]
        [TestCase(60)]
        public void HigherColours_HitMoreOften(int baseHitPercent)
        {
            foreach (var mode in new[] { CustomMode.Normal, CustomMode.Merihari })
            {
                var profile = CustomModes.Profile(mode);
                var rng = new DeterministicRandom(baseHitPercent * 31 + (int)mode);
                var outcome = new DeterministicRandom(baseHitPercent * 17 + (int)mode);
                var hits = new int[5];
                var totals = new int[5];
                for (int i = 0; i < 200000; i++)
                {
                    bool hit = outcome.Next(100) < baseHitPercent;
                    var colour = Horyu.Draw(hit, profile, rng);
                    if (!colour.HasValue) continue;
                    totals[(int)colour.Value]++;
                    if (hit) hits[(int)colour.Value]++;
                }
                double previous = -1;
                for (int c = 0; c < 5; c++)
                {
                    Assert.That(totals[c], Is.GreaterThan(0), $"{mode} colour {(HoryuColor)c} never drawn");
                    double rate = (double)hits[c] / totals[c];
                    Assert.That(rate, Is.GreaterThan(previous), $"{mode} base {baseHitPercent}% colour {(HoryuColor)c}");
                    previous = rate;
                }
            }
        }

        [Test]
        public void SameSeed_SameDraws()
        {
            List<HoryuColor?> Run()
            {
                var rng = new DeterministicRandom(555);
                var profile = CustomModes.Profile(CustomMode.Normal);
                return Enumerable.Range(0, 500).Select(i => Horyu.Draw(i % 3 == 0, profile, rng)).ToList();
            }
            CollectionAssert.AreEqual(Run(), Run());
        }

        [Test]
        public void Duration_PerFinalColour()
        {
            Assert.AreEqual(1.2f, Horyu.Duration(HoryuColor.White), 1e-5);
            Assert.AreEqual(1.5f, Horyu.Duration(HoryuColor.Purple), 1e-5);
            Assert.AreEqual(2.2f, Horyu.Duration(HoryuColor.Red), 1e-5);
            Assert.AreEqual(2.9f, Horyu.Duration(HoryuColor.Gold), 1e-5);
            Assert.AreEqual(3.6f, Horyu.Duration(HoryuColor.Gekiatsu), 1e-5);
            Assert.That(Horyu.Duration(HoryuColor.Gekiatsu), Is.LessThanOrEqualTo(3.6f + 1e-5f), "SC-007");
        }

        [Test]
        public void ColorAt_RisesOneStepEvery07Seconds_AndStopsAtTheFinal()
        {
            Assert.AreEqual(HoryuColor.White, Horyu.ColorAt(HoryuColor.Gold, 0f));
            Assert.AreEqual(HoryuColor.White, Horyu.ColorAt(HoryuColor.Gold, 0.69f));
            Assert.AreEqual(HoryuColor.Purple, Horyu.ColorAt(HoryuColor.Gold, 0.71f));
            Assert.AreEqual(HoryuColor.Red, Horyu.ColorAt(HoryuColor.Gold, 1.41f));
            Assert.AreEqual(HoryuColor.Gold, Horyu.ColorAt(HoryuColor.Gold, 2.11f));
            Assert.AreEqual(HoryuColor.Gold, Horyu.ColorAt(HoryuColor.Gold, 5f));
            Assert.AreEqual(HoryuColor.White, Horyu.ColorAt(HoryuColor.White, 5f));
        }
    }
}
