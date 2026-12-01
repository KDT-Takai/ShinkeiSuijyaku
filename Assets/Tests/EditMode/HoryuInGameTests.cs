using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 003: FR-H05, SC-003 — the final colours seen in real games (not just isolated draws) follow the tables.
    public class HoryuInGameTests
    {
        [Test]
        public void InRealGames_FinalColoursFollowTheNormalTables()
        {
            var hitColours = new List<HoryuColor>();
            var missColours = new List<HoryuColor>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var session = new GameSession(new[] { PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu }, seed,
                    profile: CustomModes.Profile(CustomMode.Normal), cpuLevel: CpuLevel.Normal);
                bool wasActive = false;
                for (int i = 0; i < 100000 && !session.Game.IsFinished; i++)
                {
                    session.Tick(0.1f);
                    bool active = session.IsHoryuActive;
                    if (wasActive && !active && session.HasLastHoryu)
                    {
                        bool hit = session.Game.States[session.LastHoryuCard] == CardState.Matched;
                        (hit ? hitColours : missColours).Add(session.LastHoryuColor);
                    }
                    wasActive = active;
                }
            }

            double Share(List<HoryuColor> list, HoryuColor c) => list.Count == 0 ? 0 : list.Count(x => x == c) * 100.0 / list.Count;
            var report = string.Join(", ", System.Enum.GetValues(typeof(HoryuColor)).Cast<HoryuColor>()
                .Select(c => $"{c} hit {Share(hitColours, c):F1}% miss {Share(missColours, c):F1}%"));
            TestContext.WriteLine($"hit holds {hitColours.Count}, miss holds {missColours.Count}: {report}");

            Assert.That(hitColours.Count, Is.GreaterThan(300), "enough hit holds");
            for (int c = 0; c < 5; c++)
            {
                double expected = CustomModes.StandardHitColors[c] / 10.0;
                Assert.That(Share(hitColours, (HoryuColor)c), Is.InRange(expected - 6.0, expected + 6.0), $"hit {(HoryuColor)c}");
            }
            Assert.That(Share(missColours, HoryuColor.Gekiatsu), Is.LessThan(3.0), "Gekiatsu is very rare on a miss");
        }
    }
}
