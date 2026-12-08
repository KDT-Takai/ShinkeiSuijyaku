using System;
using System.Collections.Generic;

namespace MemoryMatch.Core
{
    public enum PokerPhase { Flipping, ShowingBust, Finished }

    /// <summary>
    /// Rules of ポーカー衰弱 (006 FR-P05〜FR-P20): flip up to five cards, call (勝負) to take a hand and keep the turn,
    /// or bust and turn them back. One player is the solo mode with a limited number of busts.
    /// </summary>
    public sealed class PokerRules : ITable
    {
        public const int MinPlayers = 1;
        public const int MaxPlayers = 4;
        public const int SoloBursts = 10;

        public event Action<int, int> CardRevealed;

        readonly PlayerKind[] players;
        readonly CardState[] states = new CardState[Board.CardCount];
        readonly int[] scores;
        readonly int[] hands;
        readonly List<int> winners = new List<int>();
        readonly List<int> turn = new List<int>();
        int[] layout;

        public PokerRules(IReadOnlyList<PlayerKind> players, int[] layout)
        {
            if (players == null || players.Count < MinPlayers || players.Count > MaxPlayers)
            {
                throw new ArgumentException($"Player count must be {MinPlayers}-{MaxPlayers}.", nameof(players));
            }
            this.players = new PlayerKind[players.Count];
            for (int i = 0; i < players.Count; i++) this.players[i] = players[i];
            scores = new int[players.Count];
            hands = new int[players.Count];
            Reset(layout);
        }

        public IReadOnlyList<PlayerKind> Players => players;
        public IReadOnlyList<CardState> States => states;
        public IReadOnlyList<int> Scores => scores;
        /// <summary>Hands taken by each player.</summary>
        public IReadOnlyList<int> Hands => hands;
        public IReadOnlyList<int> Winners => winners;
        public IReadOnlyList<int> TurnCards => turn;
        public int CurrentPlayer { get; private set; }
        public PokerPhase Phase { get; private set; }
        /// <summary>Busts left in the solo mode; -1 in a match of two or more (no limit).</summary>
        public int BurstsLeft { get; private set; }
        /// <summary>The hand taken last (shown after a successful call).</summary>
        public PokerHand LastHand { get; private set; }

        public bool IsSolo => players.Length == 1;
        public PlayerKind CurrentPlayerKind => players[CurrentPlayer];
        public bool IsFinished => Phase == PokerPhase.Finished;
        public bool ShowingMiss => Phase == PokerPhase.ShowingBust;
        IReadOnlyList<int> ITable.Taken => hands;

        /// <summary>The hand made by the cards turned up this turn (None with fewer than two).</summary>
        public PokerHand CurrentHand => PokerHands.Evaluate(TurnCardIds());

        public bool CanFlip(int index) =>
            Phase == PokerPhase.Flipping && turn.Count < PokerHands.MaxCards &&
            index >= 0 && index < Board.CardCount && states[index] == CardState.FaceDown;

        /// <summary>勝負 is possible from the second card on (FR-P07).</summary>
        public bool CanCall => Phase == PokerPhase.Flipping && turn.Count >= PokerHands.MinCards;

        public bool TryFlip(int index)
        {
            if (!CanFlip(index)) return false;
            states[index] = CardState.FaceUp;
            turn.Add(index);
            CardRevealed?.Invoke(index, layout[index]);
            // Five cards: called automatically (FR-P09, FR-P10).
            if (turn.Count == PokerHands.MaxCards) Call();
            return true;
        }

        /// <summary>勝負: take the cards when they make a hand, otherwise bust. Returns the hand taken (None on a bust).</summary>
        public PokerHand Call()
        {
            if (!CanCall) return PokerHand.None;
            var hand = CurrentHand;
            if (hand == PokerHand.None)
            {
                Phase = PokerPhase.ShowingBust;
                if (IsSolo) BurstsLeft--;
                return hand;
            }

            foreach (int index in turn) states[index] = CardState.Matched;
            scores[CurrentPlayer] += PokerHands.Points(hand);
            hands[CurrentPlayer]++;
            LastHand = hand;
            turn.Clear();
            if (!CanContinue()) FinishGame();
            return hand;
        }

        /// <summary>After a bust has been shown: cards go face down, the turn passes (not in solo).</summary>
        public void ResolveBust()
        {
            if (Phase != PokerPhase.ShowingBust) return;
            foreach (int index in turn) states[index] = CardState.FaceDown;
            turn.Clear();
            if (!IsSolo) CurrentPlayer = (CurrentPlayer + 1) % players.Length;
            Phase = PokerPhase.Flipping;
            if ((IsSolo && BurstsLeft <= 0) || !CanContinue()) FinishGame();
        }

        public int VisibleCard(int index)
        {
            if (index < 0 || index >= Board.CardCount || states[index] == CardState.FaceDown) return -1;
            return layout[index];
        }

        /// <summary>Hidden card at a position. Internal: for tests only.</summary>
        internal int CardAt(int index) => layout[index];

        /// <summary>Cards still on the table (face down or turned up this turn).</summary>
        public int CardsLeft
        {
            get
            {
                int count = 0;
                foreach (var state in states) if (state != CardState.Matched) count++;
                return count;
            }
        }

        public void Reset(int[] newLayout)
        {
            if (newLayout == null || newLayout.Length != Board.CardCount)
            {
                throw new ArgumentException($"Layout must have {Board.CardCount} cards.", nameof(newLayout));
            }
            layout = (int[])newLayout.Clone();
            Array.Clear(states, 0, states.Length);
            Array.Clear(scores, 0, scores.Length);
            Array.Clear(hands, 0, hands.Length);
            winners.Clear();
            turn.Clear();
            CurrentPlayer = 0;
            BurstsLeft = IsSolo ? SoloBursts : -1;
            LastHand = PokerHand.None;
            Phase = PokerPhase.Flipping;
            if (!CanContinue()) FinishGame();
        }

        List<int> TurnCardIds()
        {
            var ids = new List<int>(turn.Count);
            foreach (int index in turn) ids.Add(layout[index]);
            return ids;
        }

        // FR-P14: the game goes on while a hand can still be made from the cards left.
        bool CanContinue()
        {
            var left = new List<int>();
            for (int i = 0; i < states.Length; i++) if (states[i] != CardState.Matched) left.Add(layout[i]);
            return PokerHands.CanMakeAnyHand(left);
        }

        void FinishGame()
        {
            Phase = PokerPhase.Finished;
            winners.Clear();
            int best = int.MinValue;
            foreach (int score in scores) if (score > best) best = score;
            for (int i = 0; i < scores.Length; i++) if (scores[i] == best) winners.Add(i);
        }
    }
}
