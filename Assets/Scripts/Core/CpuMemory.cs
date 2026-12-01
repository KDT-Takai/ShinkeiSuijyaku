using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>How many recently seen cards each CPU strength keeps in mind (001 v9 FR-016).</summary>
    public static class CpuLevels
    {
        public static int Capacity(CpuLevel level)
        {
            switch (level)
            {
                case CpuLevel.Weak: return 4;
                case CpuLevel.Normal: return 6;
                default: return int.MaxValue;
            }
        }
    }

    /// <summary>
    /// What the CPU has seen: positions and card ids of cards that were turned face up
    /// by anyone (FR-016). Matched cards are forgotten. Shared by all CPU seats.
    /// Only the most recent <see cref="Capacity"/> sightings are kept; older ones are forgotten (v9).
    /// </summary>
    public sealed class CpuMemory
    {
        readonly Dictionary<int, int> seen = new Dictionary<int, int>();
        // Positions from oldest to newest sighting.
        readonly List<int> order = new List<int>();
        readonly List<int> scratch = new List<int>();
        MemoryRules game;

        public CpuMemory(int capacity = int.MaxValue)
        {
            Capacity = capacity;
        }

        /// <summary>Most cards kept in mind at once.</summary>
        public int Capacity { get; }

        public int Count
        {
            get { ForgetMatched(); return seen.Count; }
        }

        public void Attach(MemoryRules target)
        {
            if (game != null)
            {
                game.CardRevealed -= Observe;
            }
            game = target;
            game.CardRevealed += Observe;
        }

        public bool TryGetCard(int index, out int card)
        {
            ForgetMatched();
            return seen.TryGetValue(index, out card);
        }

        /// <summary>Remembered positions that are still in play.</summary>
        public IReadOnlyCollection<int> KnownPositions()
        {
            ForgetMatched();
            return seen.Keys;
        }

        public void Clear()
        {
            seen.Clear();
            order.Clear();
        }

        void Observe(int index, int card)
        {
            ForgetMatched();
            seen[index] = card;
            order.Remove(index);
            order.Add(index);
            while (order.Count > Capacity)
            {
                seen.Remove(order[0]);
                order.RemoveAt(0);
            }
        }

        // Cards are marked Matched after they are revealed, so prune lazily on every read.
        void ForgetMatched()
        {
            if (game == null) return;

            scratch.Clear();
            foreach (int index in seen.Keys)
            {
                if (game.States[index] == CardState.Matched) scratch.Add(index);
            }
            foreach (int index in scratch)
            {
                seen.Remove(index);
                order.Remove(index);
            }
        }
    }
}
