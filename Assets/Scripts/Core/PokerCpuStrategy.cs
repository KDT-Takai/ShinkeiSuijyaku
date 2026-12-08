using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// The CPU of ポーカー衰弱 (006 FR-P21〜FR-P23, research R4). Each step it looks for the best hand it can be sure of,
    /// made of the cards turned up this turn and the face-down cards it remembers. With one it flips the next card of
    /// that hand or calls; without one it flips a card it has not seen.
    /// </summary>
    public static class PokerCpuStrategy
    {
        /// <summary>Returned by <see cref="Next"/> when the CPU calls (勝負).</summary>
        public const int Call = -1;

        sealed class Plan
        {
            public readonly List<int> Positions = new List<int>();
            public int Points;
        }

        /// <returns>Position to flip next, or <see cref="Call"/>.</returns>
        public static int Next(PokerRules game, CpuMemory memory, DeterministicRandom rng)
        {
            var turn = game.TurnCards;
            var plan = BestSureHand(game, memory);
            if (plan != null)
            {
                foreach (int index in plan.Positions)
                {
                    if (!Contains(turn, index)) return index;
                }
                return Call;
            }

            if (turn.Count < PokerHands.MaxCards)
            {
                int pick = PickFaceDown(game, rng, memory, unseenOnly: true);
                if (pick < 0) pick = PickFaceDown(game, rng, memory, unseenOnly: false);
                if (pick >= 0) return pick;
            }
            return Call;
        }

        /// <summary>The best sure hand that keeps every card already turned up this turn, or null.</summary>
        static Plan BestSureHand(PokerRules game, CpuMemory memory)
        {
            var turn = game.TurnCards;
            var card = new Dictionary<int, int>();
            var byRank = new List<int>[Card.RankCount + 1];
            var bySuit = new List<int>[Card.SuitCount];
            for (int r = 0; r < byRank.Length; r++) byRank[r] = new List<int>();
            for (int s = 0; s < bySuit.Length; s++) bySuit[s] = new List<int>();
            var turnRank = new int[Card.RankCount + 1];
            var turnSuits = new HashSet<int>();

            // Cards turned up this turn come first in every list, so plans always keep them.
            foreach (int index in turn)
            {
                int id = game.VisibleCard(index);
                card[index] = id;
                byRank[Card.Rank(id)].Add(index);
                bySuit[Card.Suit(id)].Add(index);
                turnRank[Card.Rank(id)]++;
                turnSuits.Add(Card.Suit(id));
            }
            var known = new List<int>();
            foreach (int index in memory.KnownPositions())
            {
                if (game.States[index] == CardState.FaceDown) known.Add(index);
            }
            known.Sort();
            foreach (int index in known)
            {
                memory.TryGetCard(index, out int id);
                card[index] = id;
                byRank[Card.Rank(id)].Add(index);
                bySuit[Card.Suit(id)].Add(index);
            }

            Plan best = null;
            void Consider(List<int> positions)
            {
                if (positions.Count < turn.Count || positions.Count > PokerHands.MaxCards) return;
                var ids = new List<int>();
                foreach (int index in positions) ids.Add(card[index]);
                int points = PokerHands.Points(PokerHands.Evaluate(ids));
                if (points == 0) return;
                if (best == null || points > best.Points || (points == best.Points && positions.Count < best.Positions.Count))
                {
                    best = new Plan { Points = points };
                    best.Positions.AddRange(positions);
                }
            }

            // Same rank: pair, three and four of a kind.
            for (int r = 1; r <= Card.RankCount; r++)
            {
                if (!OnlyRanks(turnRank, r, r, turn.Count)) continue;
                for (int size = 2; size <= 4; size++)
                {
                    if (byRank[r].Count >= size) Consider(byRank[r].GetRange(0, size));
                }
            }

            // Two ranks: two pair and full house.
            for (int a = 1; a <= Card.RankCount; a++)
            {
                for (int b = 1; b <= Card.RankCount; b++)
                {
                    if (a == b || !OnlyRanks(turnRank, a, b, turn.Count)) continue;
                    if (a < b && turnRank[a] <= 2 && turnRank[b] <= 2 && byRank[a].Count >= 2 && byRank[b].Count >= 2)
                    {
                        var two = byRank[a].GetRange(0, 2);
                        two.AddRange(byRank[b].GetRange(0, 2));
                        Consider(two);
                    }
                    if (turnRank[a] <= 3 && turnRank[b] <= 2 && byRank[a].Count >= 3 && byRank[b].Count >= 2)
                    {
                        var full = byRank[a].GetRange(0, 3);
                        full.AddRange(byRank[b].GetRange(0, 2));
                        Consider(full);
                    }
                }
            }

            // Flush.
            for (int s = 0; s < Card.SuitCount; s++)
            {
                if (turnSuits.Count > 1 || (turnSuits.Count == 1 && !turnSuits.Contains(s))) continue;
                if (bySuit[s].Count >= 5) Consider(bySuit[s].GetRange(0, 5));
            }

            // Straight (any suit) and straight flush (one suit).
            foreach (int start in PokerHands.StraightStarts())
            {
                for (int suit = -1; suit < Card.SuitCount; suit++)
                {
                    var run = Run(start, suit, turn, turnRank, byRank, card);
                    if (run != null) Consider(run);
                }
            }
            return best;
        }

        // Positions for five ranks in a row (any suit when suit is -1), keeping the turned-up cards; null if one is missing.
        static List<int> Run(int start, int suit, IReadOnlyList<int> turn, int[] turnRank, List<int>[] byRank,
            Dictionary<int, int> card)
        {
            var ranks = new List<int>();
            for (int step = 0; step < 5; step++) ranks.Add(PokerHands.RankInRun(start, step));
            foreach (int index in turn)
            {
                int id = card[index];
                if (!ranks.Contains(Card.Rank(id)) || turnRank[Card.Rank(id)] > 1) return null;
                if (suit >= 0 && Card.Suit(id) != suit) return null;
            }

            var positions = new List<int>();
            foreach (int rank in ranks)
            {
                int found = -1;
                foreach (int index in byRank[rank])
                {
                    if (suit >= 0 && Card.Suit(card[index]) != suit) continue;
                    found = index;
                    break;
                }
                if (found < 0) return null;
                positions.Add(found);
            }
            return positions;
        }

        // Every card turned up this turn has rank a or b.
        static bool OnlyRanks(int[] turnRank, int a, int b, int turnCount)
        {
            int inside = turnRank[a] + (a == b ? 0 : turnRank[b]);
            return inside == turnCount;
        }

        static bool Contains(IReadOnlyList<int> list, int value)
        {
            foreach (int v in list) if (v == value) return true;
            return false;
        }

        static int PickFaceDown(PokerRules game, DeterministicRandom rng, CpuMemory memory, bool unseenOnly)
        {
            var choices = new List<int>();
            for (int i = 0; i < Board.CardCount; i++)
            {
                if (game.States[i] != CardState.FaceDown) continue;
                if (unseenOnly && memory.TryGetCard(i, out _)) continue;
                choices.Add(i);
            }
            return choices.Count == 0 ? -1 : choices[rng.Next(choices.Count)];
        }
    }
}
