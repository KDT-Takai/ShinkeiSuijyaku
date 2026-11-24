using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// What the CPU has seen: positions and card ids of cards that were turned face up
    /// by anyone (FR-016). Matched cards are forgotten. Shared by all CPU seats.
    /// </summary>
    public sealed class CpuMemory
    {
        readonly Dictionary<int, int> seen = new Dictionary<int, int>();
        readonly List<int> scratch = new List<int>();
        MemoryRules game;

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
        }

        void Observe(int index, int card)
        {
            seen[index] = card;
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
            }
        }
    }
}
