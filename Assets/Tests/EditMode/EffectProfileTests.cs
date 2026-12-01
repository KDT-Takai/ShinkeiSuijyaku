using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 003: FR-H04, FR-H05, FR-H15 → H4, H8
    public class EffectProfileTests
    {
        [Test]
        public void Modes_InSettingsOrder_DefaultNormal()
        {
            CollectionAssert.AreEqual(
                new[] { CustomMode.Off, CustomMode.Normal, CustomMode.SakibareMode, CustomMode.SakiyomiChance, CustomMode.Merihari },
                CustomModes.All.ToArray());
            Assert.AreEqual(CustomMode.Normal, CustomModes.Default);
        }

        [TestCase(CustomMode.Off, 0, 0, 0, false)]
        [TestCase(CustomMode.Normal, 25, 40, 8, false)]
        [TestCase(CustomMode.SakibareMode, 50, 40, 8, false)]
        [TestCase(CustomMode.SakiyomiChance, 25, 30, 3, false)]
        [TestCase(CustomMode.Merihari, 10, 30, 5, true)]
        public void Profiles_MatchTheTable(CustomMode mode, int sakibare, int horyuHit, int horyuMiss, bool merihari)
        {
            var p = CustomModes.Profile(mode);
            Assert.AreEqual(sakibare, p.SakibareRate);
            Assert.AreEqual(horyuHit, p.HoryuHitRate);
            Assert.AreEqual(horyuMiss, p.HoryuMissRate);
            CollectionAssert.AreEqual(merihari ? CustomModes.MerihariHitColors : CustomModes.StandardHitColors, p.HitColors.ToArray());
            CollectionAssert.AreEqual(merihari ? CustomModes.MerihariMissColors : CustomModes.StandardMissColors, p.MissColors.ToArray());
        }

        [Test]
        public void ColourTables_AreAsSpecified_AndSumTo1000()
        {
            CollectionAssert.AreEqual(new[] { 50, 200, 300, 300, 150 }, CustomModes.StandardHitColors.ToArray());
            CollectionAssert.AreEqual(new[] { 450, 350, 150, 48, 2 }, CustomModes.StandardMissColors.ToArray());
            CollectionAssert.AreEqual(new[] { 50, 100, 250, 400, 200 }, CustomModes.MerihariHitColors.ToArray());
            CollectionAssert.AreEqual(new[] { 600, 300, 80, 20, 0 }, CustomModes.MerihariMissColors.ToArray());
            foreach (var table in new[] { CustomModes.StandardHitColors, CustomModes.StandardMissColors, CustomModes.MerihariHitColors, CustomModes.MerihariMissColors })
            {
                Assert.AreEqual(1000, table.Sum());
            }
        }

        [Test]
        public void HitToMissRatio_RisesWithTheColour()
        {
            foreach (var (hit, miss) in new[] {
                (CustomModes.StandardHitColors, CustomModes.StandardMissColors),
                (CustomModes.MerihariHitColors, CustomModes.MerihariMissColors) })
            {
                double previous = -1;
                for (int c = 0; c < 5; c++)
                {
                    double ratio = miss[c] == 0 ? double.PositiveInfinity : (double)hit[c] / miss[c];
                    Assert.That(ratio, Is.GreaterThan(previous), $"colour {c}");
                    previous = ratio;
                }
            }
        }

        [Test]
        public void Expectation_DisplayValues()
        {
            Assert.AreEqual(5, CustomModes.Expectation(HoryuColor.White));
            Assert.AreEqual(20, CustomModes.Expectation(HoryuColor.Purple));
            Assert.AreEqual(50, CustomModes.Expectation(HoryuColor.Red));
            Assert.AreEqual(80, CustomModes.Expectation(HoryuColor.Gold));
            Assert.AreEqual(98, CustomModes.Expectation(HoryuColor.Gekiatsu));
        }

        [Test]
        public void Normalize_KeepsValidIndices_OtherwiseNormal()
        {
            for (int i = 0; i < 5; i++) Assert.AreEqual((CustomMode)i, CustomModes.Normalize(i));
            Assert.AreEqual(CustomMode.Normal, CustomModes.Normalize(-1));
            Assert.AreEqual(CustomMode.Normal, CustomModes.Normalize(5));
        }

        [Test]
        public void OffProfile_IsAllZero()
        {
            Assert.AreEqual(0, EffectProfile.Off.SakibareRate);
            Assert.AreEqual(0, EffectProfile.Off.HoryuHitRate);
            Assert.AreEqual(0, EffectProfile.Off.HoryuMissRate);
        }
    }
}
