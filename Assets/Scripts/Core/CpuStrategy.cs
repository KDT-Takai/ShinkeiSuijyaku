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

        // Classic: same rank. 13衰弱 (008 FR-T14 / FR-T15): adding up to 13.
        static bool Takes(MemoryRules game, int a, int b) =>
            game.Rule == PairRule.SumThirteen ? Card.SumsToThirteen(a, b) : Card.IsPair(a, b);

        static int ChooseFirst(MemoryRules game, CpuMemory memory, DeterministicRandom rng)
        {
            if (game.Rule == PairRule.SumThirteen)
            {
                // (a) A remembered king (taken alone), then (b) the lower position of a remembered 13 pair.
                // Kings are taken the moment they turn up, so (a) only matters if one is ever remembered.
                var known = SortedKnown(game, memory);
                foreach (int index in known)
                {
                    memory.TryGetCard(index, out int card);
                    if (Card.IsKing(card)) return index;
                }
                foreach (int index in known)
                {
                    memory.TryGetCard(index, out int card);
                    foreach (int other in known)
                    {
                        if (other != index && memory.TryGetCard(other, out int otherCard) && Card.SumsToThirteen(card, otherCard))
                        {
                            return index;
                        }
                    }
                }
                int fresh = PickUnseen(game, memory, rng, exclude: -1);
                return fresh >= 0 ? fresh : PickFaceDown(game, rng, exclude: -1);
            }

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

            // (b) A remembered card that is taken with the first card (same rank, or adding to 13).
            foreach (int index in SortedKnown(game, memory))
            {
                if (index != first && memory.TryGetCard(index, out int card) && Takes(game, card, firstCard))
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
