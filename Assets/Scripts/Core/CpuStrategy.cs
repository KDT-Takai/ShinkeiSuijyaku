using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// Chooses the CPU's next card using only public board state and <see cref="CpuMemory"/> (FR-016, FR-017).
    /// </summary>
    public static class CpuStrategy
    {
        /// <returns>Index of the next card to flip, or -1 when no move is possible.</returns>
        public static int Choose(MemoryRules game, CpuMemory memory, DeterministicRandom rng)
        {
            if (game.Phase == TurnPhase.AwaitingFirst)
            {
                return ChooseFirst(game, memory, rng);
            }
            if (game.Phase == TurnPhase.AwaitingSecond)
            {
                return ChooseSecond(game, memory, rng);
            }
            return -1;
        }

        static int ChooseFirst(MemoryRules game, CpuMemory memory, DeterministicRandom rng)
        {
            // (a) Two remembered cards of the same rank.
            var firstByRank = new Dictionary<int, int>();
            foreach (int index in SortedKnown(game, memory))
            {
                memory.TryGetCard(index, out int card);
                int rank = Card.Rank(card);
                if (firstByRank.TryGetValue(rank, out int other))
                {
                    return other;
                }
                firstByRank[rank] = index;
            }

            // (b) Otherwise an unseen card.
            int unseen = PickUnseen(game, memory, rng, exclude: -1);
            return unseen >= 0 ? unseen : PickFaceDown(game, rng, exclude: -1);
        }

        static int ChooseSecond(MemoryRules game, CpuMemory memory, DeterministicRandom rng)
        {
            int first = game.FirstIndex;
            int firstCard = game.VisibleCard(first);

            // (b) A remembered card of the same rank as the first card.
            foreach (int index in SortedKnown(game, memory))
            {
                if (index != first && memory.TryGetCard(index, out int card) && Card.IsPair(card, firstCard))
                {
                    return index;
                }
            }

            // (c) Another unseen card.
            int unseen = PickUnseen(game, memory, rng, exclude: first);
            if (unseen >= 0)
            {
                return unseen;
            }

            // Everything has been seen but no partner is remembered: any face-down card.
            return PickFaceDown(game, rng, exclude: first);
        }

        static List<int> SortedKnown(MemoryRules game, CpuMemory memory)
        {
            var known = new List<int>();
            foreach (int index in memory.KnownPositions())
            {
                if (game.States[index] == CardState.FaceDown || index == game.FirstIndex) known.Add(index);
            }
            known.Sort();
            return known;
        }

        static int PickUnseen(MemoryRules game, CpuMemory memory, DeterministicRandom rng, int exclude)
        {
            var candidates = new List<int>();
            for (int i = 0; i < Board.CardCount; i++)
            {
                if (i != exclude && game.States[i] == CardState.FaceDown && !memory.TryGetCard(i, out _))
                {
                    candidates.Add(i);
                }
            }
            return candidates.Count == 0 ? -1 : candidates[rng.Next(candidates.Count)];
        }

        static int PickFaceDown(MemoryRules game, DeterministicRandom rng, int exclude)
        {
            var candidates = new List<int>();
            for (int i = 0; i < Board.CardCount; i++)
            {
                if (i != exclude && game.States[i] == CardState.FaceDown) candidates.Add(i);
            }
            return candidates.Count == 0 ? -1 : candidates[rng.Next(candidates.Count)];
        }
    }
}
