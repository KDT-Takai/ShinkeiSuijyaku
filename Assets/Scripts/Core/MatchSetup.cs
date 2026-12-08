using System.Collections.Generic;
using System;

namespace MemoryMatch.Core
{
    /// <summary>
    /// The match chosen on the setup screen (004 FR-T04〜FR-T06): number of players, each seat human or CPU,
    /// CPU strength and the spectating speed (used only when every seat in play is a CPU).
    /// </summary>
    public sealed class MatchSetup
    {
        public const int MinPlayers = MemoryRules.MinPlayers;
        public const int MaxPlayers = MemoryRules.MaxPlayers;
        static readonly int[] speeds = { 1, 2, 4 };

        /// <summary>Spectating speeds to choose from, slowest first.</summary>
        public static IReadOnlyList<int> Speeds => speeds;

        readonly PlayerKind[] seats = { PlayerKind.Human, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu };

        /// <param name="minCount">Fewest players: 2 for the classic game, 1 for ポーカー衰弱 (006 FR-P02).</param>
        public MatchSetup(int minCount = MinPlayers)
        {
            MinCount = minCount < 1 ? 1 : minCount > MaxPlayers ? MaxPlayers : minCount;
            PlayerCount = MinCount;
        }

        /// <summary>Fewest players this setup allows.</summary>
        public int MinCount { get; }
        public int PlayerCount { get; private set; }
        /// <summary>One player: the solo mode, P1 is always the human.</summary>
        public bool Solo => PlayerCount == 1;
        public CpuLevel CpuLevel { get; private set; } = CpuLevel.Normal;
        public int SpectateSpeed { get; private set; } = 1;

        public PlayerKind Seat(int index) => seats[index];

        /// <summary>Seats in play, in order.</summary>
        public PlayerKind[] Players()
        {
            if (Solo) return new[] { PlayerKind.Human };
            var players = new PlayerKind[PlayerCount];
            Array.Copy(seats, players, PlayerCount);
            return players;
        }

        /// <summary>Every seat in play is a CPU: the match is watched, not played.</summary>
        public bool AllCpu
        {
            get
            {
                if (Solo) return false;
                for (int i = 0; i < PlayerCount; i++) if (seats[i] != PlayerKind.Cpu) return false;
                return true;
            }
        }

        /// <summary>Time multiplier for the match: the spectating speed when all CPU, otherwise 1.</summary>
        public int EffectiveSpeed => AllCpu ? SpectateSpeed : 1;

        public void ChangeCount(int delta) => PlayerCount = Clamp(PlayerCount + delta, MinCount, MaxPlayers);

        public void ToggleSeat(int index) =>
            seats[index] = seats[index] == PlayerKind.Human ? PlayerKind.Cpu : PlayerKind.Human;

        public void ChangeLevel(int delta) => CpuLevel = (CpuLevel)Clamp((int)CpuLevel + delta, 0, 2);

        public void ChangeSpeed(int delta)
        {
            int i = Array.IndexOf(speeds, SpectateSpeed);
            SpectateSpeed = speeds[Clamp(i + delta, 0, speeds.Length - 1)];
        }

        /// <summary>Saved form, e.g. "3|C,C,C,C|0|2" (count | seats | strength 0-2 | speed).</summary>
        public string Serialize()
        {
            var kinds = new string[seats.Length];
            for (int i = 0; i < seats.Length; i++) kinds[i] = seats[i] == PlayerKind.Human ? "H" : "C";
            return $"{PlayerCount}|{string.Join(",", kinds)}|{(int)CpuLevel}|{SpectateSpeed}";
        }

        /// <summary>Reads a saved form; anything unreadable gives the defaults.</summary>
        public static MatchSetup Parse(string text, int minCount = MinPlayers)
        {
            var result = new MatchSetup(minCount);
            if (string.IsNullOrEmpty(text)) return result;
            var parts = text.Split('|');
            if (parts.Length != 4) return result;
            if (!int.TryParse(parts[0], out int count) || count < result.MinCount || count > MaxPlayers) return result;
            var kinds = parts[1].Split(',');
            if (kinds.Length != MaxPlayers) return result;
            var seats = new PlayerKind[MaxPlayers];
            for (int i = 0; i < MaxPlayers; i++)
            {
                if (kinds[i] == "H") seats[i] = PlayerKind.Human;
                else if (kinds[i] == "C") seats[i] = PlayerKind.Cpu;
                else return result;
            }
            if (!int.TryParse(parts[2], out int level) || level < 0 || level > 2) return result;
            if (!int.TryParse(parts[3], out int speed) || Array.IndexOf(speeds, speed) < 0) return result;

            result.PlayerCount = count;
            Array.Copy(seats, result.seats, MaxPlayers);
            result.CpuLevel = (CpuLevel)level;
            result.SpectateSpeed = speed;
            return result;
        }

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
