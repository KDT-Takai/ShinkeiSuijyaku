using System.Collections.Generic;

namespace MemoryMatch.Core
{
    public enum BoardEventKind { Restarted, Flipped, Matched, Missed, FlippedBack, TurnChanged, Cleared }

    /// <summary>Something the view should show. Derived from state changes; never changes the rules.</summary>
    public readonly struct BoardEvent
    {
        public BoardEvent(BoardEventKind kind, int indexA = -1, int indexB = -1, int player = -1, int scoreDelta = 0,
            IReadOnlyList<int> indexes = null)
        {
            Kind = kind;
            IndexA = indexA;
            IndexB = indexB;
            Player = player;
            ScoreDelta = scoreDelta;
            Indexes = indexes ?? Pair(indexA, indexB);
        }

        public BoardEventKind Kind { get; }
        public int IndexA { get; }
        public int IndexB { get; }
        public int Player { get; }
        public int ScoreDelta { get; }
        /// <summary>Every card of a match or miss: two in classic, two to five in poker (006).</summary>
        public IReadOnlyList<int> Indexes { get; }

        /// <summary>Short text published for unity-cli verification (contracts/game-state.md: lastEffect).</summary>
        public string Describe()
        {
            switch (Kind)
            {
                case BoardEventKind.Flipped: return $"Flip {IndexA}";
                case BoardEventKind.Matched: return $"Match {string.Join(",", Indexes)} P{Player + 1} {Signed(ScoreDelta)}";
                case BoardEventKind.Missed: return $"Miss {string.Join(",", Indexes)} P{Player + 1} {Signed(ScoreDelta)}";
                case BoardEventKind.FlippedBack: return $"FlipBack {IndexA}";
                case BoardEventKind.TurnChanged: return $"Turn P{Player + 1}";
                case BoardEventKind.Cleared: return "Clear";
                default: return "Restart";
            }
        }

        static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        static IReadOnlyList<int> Pair(int a, int b)
        {
            var list = new List<int>(2);
            if (a >= 0) list.Add(a);
            if (b >= 0) list.Add(b);
            return list;
        }
    }

    /// <summary>A copy of the visible game state at one moment.</summary>
    public sealed class BoardSnapshot
    {
        public CardState[] States;
        public bool ShowingMiss;
        public bool IsFinished;
        public int CurrentPlayer;
        public int[] Scores;
        public int[] TurnCards;
        public int RestartCount;

        public static BoardSnapshot From(ITable rules, int restartCount)
        {
            var states = new CardState[rules.States.Count];
            for (int i = 0; i < states.Length; i++) states[i] = rules.States[i];
            var scores = new int[rules.Scores.Count];
            for (int i = 0; i < scores.Length; i++) scores[i] = rules.Scores[i];
            var turn = new int[rules.TurnCards.Count];
            for (int i = 0; i < turn.Length; i++) turn[i] = rules.TurnCards[i];
            return new BoardSnapshot
            {
                States = states,
                ShowingMiss = rules.ShowingMiss,
                IsFinished = rules.IsFinished,
                CurrentPlayer = rules.CurrentPlayer,
                Scores = scores,
                TurnCards = turn,
                RestartCount = restartCount,
            };
        }
    }

    /// <summary>Turns the difference between two snapshots into view events (v4, FR-024〜FR-029).</summary>
    public static class BoardEventDetector
    {
        public static List<BoardEvent> Diff(BoardSnapshot before, BoardSnapshot after)
        {
            var events = new List<BoardEvent>();
            if (after.RestartCount != before.RestartCount)
            {
                events.Add(new BoardEvent(BoardEventKind.Restarted));
                return events;
            }

            var newlyMatched = new List<int>();
            for (int i = 0; i < after.States.Length; i++)
            {
                var was = before.States[i];
                var now = after.States[i];
                if (was == CardState.FaceDown && now != CardState.FaceDown)
                {
                    events.Add(new BoardEvent(BoardEventKind.Flipped, i));
                }
                if (was != CardState.Matched && now == CardState.Matched)
                {
                    newlyMatched.Add(i);
                }
            }

            int player = before.CurrentPlayer;
            int delta = after.Scores[player] - before.Scores[player];
            // Two cards, or a king alone in 13衰弱 (008).
            if (newlyMatched.Count >= 1)
            {
                events.Add(new BoardEvent(BoardEventKind.Matched, newlyMatched[0],
                    newlyMatched.Count > 1 ? newlyMatched[1] : -1, player, delta, newlyMatched));
            }
            if (!before.ShowingMiss && after.ShowingMiss)
            {
                var turn = after.TurnCards;
                events.Add(new BoardEvent(BoardEventKind.Missed, turn.Length > 0 ? turn[0] : -1, turn.Length > 1 ? turn[1] : -1,
                    player, delta, turn));
            }

            for (int i = 0; i < after.States.Length; i++)
            {
                if (before.States[i] == CardState.FaceUp && after.States[i] == CardState.FaceDown)
                {
                    events.Add(new BoardEvent(BoardEventKind.FlippedBack, i));
                }
            }

            if (after.CurrentPlayer != before.CurrentPlayer)
            {
                events.Add(new BoardEvent(BoardEventKind.TurnChanged, player: after.CurrentPlayer));
            }
            if (!before.IsFinished && after.IsFinished)
            {
                events.Add(new BoardEvent(BoardEventKind.Cleared));
            }
            return events;
        }
    }
}
