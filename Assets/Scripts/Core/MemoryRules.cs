using System;
using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// Rules of the game: flipping, pair judgement, turns, scores and the end of the game.
    /// Classic takes two cards of the same rank; 13衰弱 takes two cards adding to 13 or a king alone (008 research R1).
    /// </summary>
    public sealed class MemoryRules : ITable
    {
        public const int MinPlayers = 2;
        public const int MaxPlayers = 4;
        public const int MatchPoints = 100;
        public const int MissPenalty = 10;

        /// <summary>Raised with (index, cardId) whenever a card turns face up.</summary>
        public event Action<int, int> CardRevealed;

        readonly PlayerKind[] players;
        readonly CardState[] states = new CardState[Board.CardCount];
        readonly int[] scores;
        readonly int[] pairs;
        readonly int[] cardsTaken;
        readonly int[] misses;
        readonly List<int> winners = new List<int>();
        int[] layout;

        public MemoryRules(IReadOnlyList<PlayerKind> players, int[] layout, PairRule rule = PairRule.SameRank)
        {
            Rule = rule;
            if (players == null || players.Count < MinPlayers || players.Count > MaxPlayers)
            {
                throw new ArgumentException($"Player count must be {MinPlayers}-{MaxPlayers}.", nameof(players));
            }

            this.players = new PlayerKind[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                this.players[i] = players[i];
            }
            scores = new int[players.Count];
            pairs = new int[players.Count];
            cardsTaken = new int[players.Count];
            misses = new int[players.Count];
            Reset(layout);
        }

        public PairRule Rule { get; }
        public IReadOnlyList<PlayerKind> Players => players;
        public IReadOnlyList<CardState> States => states;
        public IReadOnlyList<int> Scores => scores;
        public IReadOnlyList<int> Pairs => pairs;
        /// <summary>Cards each player has taken (13衰弱 shows these, since a king is taken alone).</summary>
        public IReadOnlyList<int> CardsTaken => cardsTaken;
        public IReadOnlyList<int> Misses => misses;
        public IReadOnlyList<int> Winners => winners;
        public int CurrentPlayer { get; private set; }
        public TurnPhase Phase { get; private set; }
        public int FirstIndex { get; private set; }
        public int SecondIndex { get; private set; }
        /// <summary>How many times cards were taken (pairs, or a king alone in 13衰弱).</summary>
        public int MatchedPairs { get; private set; }
        /// <summary>Cards no longer on the board; the game ends at 52 (008 research R2).</summary>
        public int TakenCards { get; private set; }
        public int TotalMisses { get; private set; }

        public PlayerKind CurrentPlayerKind => players[CurrentPlayer];
        public bool IsFinished => Phase == TurnPhase.Cleared;

        IReadOnlyList<int> ITable.Taken => pairs;
        bool ITable.ShowingMiss => Phase == TurnPhase.ShowingMismatch;
        IReadOnlyList<int> ITable.TurnCards
        {
            get
            {
                var cards = new List<int>(2);
                if (FirstIndex >= 0) cards.Add(FirstIndex);
                if (SecondIndex >= 0) cards.Add(SecondIndex);
                return cards;
            }
        }

        /// <summary>Whether <see cref="TryFlip"/> would accept this position now. Changes nothing.</summary>
        public bool CanFlip(int index) =>
            (Phase == TurnPhase.AwaitingFirst || Phase == TurnPhase.AwaitingSecond) &&
            index >= 0 && index < Board.CardCount && states[index] == CardState.FaceDown;

        public FlipResult TryFlip(int index)
        {
            if (!CanFlip(index))
            {
                return FlipResult.Rejected;
            }

            states[index] = CardState.FaceUp;
            CardRevealed?.Invoke(index, layout[index]);

            bool thirteen = Rule == PairRule.SumThirteen;
            if (thirteen && Card.IsKing(layout[index]))
            {
                // 008 FR-T07 / FR-T08: a king is taken on its own; a first card already up is shown, then returned.
                int first = Phase == TurnPhase.AwaitingSecond ? FirstIndex : -1;
                Take(index);
                if (first >= 0 && Phase != TurnPhase.Cleared)
                {
                    FirstIndex = first;
                    Phase = TurnPhase.ShowingReturn;
                }
                return FlipResult.Match;
            }

            if (Phase == TurnPhase.AwaitingFirst)
            {
                FirstIndex = index;
                Phase = TurnPhase.AwaitingSecond;
                return FlipResult.First;
            }

            SecondIndex = index;
            bool taken = thirteen
                ? Card.SumsToThirteen(layout[FirstIndex], layout[SecondIndex])
                : Card.IsPair(layout[FirstIndex], layout[SecondIndex]);
            if (taken)
            {
                Take(FirstIndex, SecondIndex);
                return FlipResult.Match;
            }

            scores[CurrentPlayer] = Math.Max(0, scores[CurrentPlayer] - MissPenalty);
            misses[CurrentPlayer]++;
            TotalMisses++;
            Phase = TurnPhase.ShowingMismatch;
            return FlipResult.Mismatch;
        }

        /// <summary>13衰弱: after a second-card king, the first card turns back and the same player goes on (FR-T08).</summary>
        public void ResolveReturn()
        {
            if (Phase != TurnPhase.ShowingReturn)
            {
                return;
            }

            states[FirstIndex] = CardState.FaceDown;
            ClearTurnCards();
            Phase = TurnPhase.AwaitingFirst;
        }

        public void ResolveMismatch()
        {
            if (Phase != TurnPhase.ShowingMismatch)
            {
                return;
            }

            states[FirstIndex] = CardState.FaceDown;
            states[SecondIndex] = CardState.FaceDown;
            ClearTurnCards();
            CurrentPlayer = (CurrentPlayer + 1) % players.Length;
            Phase = TurnPhase.AwaitingFirst;
        }

        /// <summary>Card id of a face-up or matched card; -1 for a face-down card (never reveals hidden cards).</summary>
        public int VisibleCard(int index)
        {
            if (index < 0 || index >= Board.CardCount || states[index] == CardState.FaceDown)
            {
                return -1;
            }
            return layout[index];
        }

        /// <summary>Hidden card at a position. Internal: for reproducibility tests only.</summary>
        internal int CardAt(int index) => layout[index];

        public void Reset(int[] newLayout)
        {
            if (newLayout == null || newLayout.Length != Board.CardCount)
            {
                throw new ArgumentException($"Layout must have {Board.CardCount} cards.", nameof(newLayout));
            }

            layout = (int[])newLayout.Clone();
            Array.Clear(states, 0, states.Length);
            Array.Clear(scores, 0, scores.Length);
            Array.Clear(pairs, 0, pairs.Length);
            Array.Clear(cardsTaken, 0, cardsTaken.Length);
            Array.Clear(misses, 0, misses.Length);
            winners.Clear();
            CurrentPlayer = 0;
            MatchedPairs = 0;
            TakenCards = 0;
            TotalMisses = 0;
            ClearTurnCards();
            Phase = TurnPhase.AwaitingFirst;
        }

        /// <summary>Takes one or two cards for the current player (+100) and ends the game when the board is empty.</summary>
        void Take(int a, int b = -1)
        {
            states[a] = CardState.Matched;
            TakenCards++;
            cardsTaken[CurrentPlayer]++;
            if (b >= 0)
            {
                states[b] = CardState.Matched;
                TakenCards++;
                cardsTaken[CurrentPlayer]++;
            }
            scores[CurrentPlayer] += MatchPoints;
            pairs[CurrentPlayer]++;
            MatchedPairs++;
            ClearTurnCards();
            if (TakenCards == Board.CardCount)
            {
                FinishGame();
            }
            else
            {
                Phase = TurnPhase.AwaitingFirst;
            }
        }

        void FinishGame()
        {
            Phase = TurnPhase.Cleared;
            int best = 0;
            foreach (int score in scores)
            {
                if (score > best) best = score;
            }
            for (int i = 0; i < scores.Length; i++)
            {
                if (scores[i] == best) winners.Add(i);
            }
        }

        void ClearTurnCards()
        {
            FirstIndex = -1;
            SecondIndex = -1;
        }
    }
}
