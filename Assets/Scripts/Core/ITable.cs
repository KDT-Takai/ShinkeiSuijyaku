using System;
using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// What the table views, the event detector and the CPU memory read from either rule set
    /// (classic <see cref="MemoryRules"/> or <see cref="PokerRules"/>, 006 research R1).
    /// </summary>
    public interface ITable
    {
        /// <summary>Raised with (index, cardId) whenever a card turns face up.</summary>
        event Action<int, int> CardRevealed;

        IReadOnlyList<PlayerKind> Players { get; }
        IReadOnlyList<CardState> States { get; }
        IReadOnlyList<int> Scores { get; }
        /// <summary>What each player has taken: pairs (classic) or hands (poker).</summary>
        IReadOnlyList<int> Taken { get; }
        IReadOnlyList<int> Winners { get; }
        int CurrentPlayer { get; }
        PlayerKind CurrentPlayerKind { get; }
        bool IsFinished { get; }
        /// <summary>A miss (classic) or bust (poker) is being shown before the cards turn back.</summary>
        bool ShowingMiss { get; }
        /// <summary>Positions turned face up this turn, in order.</summary>
        IReadOnlyList<int> TurnCards { get; }
        /// <summary>Card id of a face-up or matched card; -1 for a face-down card.</summary>
        int VisibleCard(int index);
    }

    /// <summary>One match in progress: rules plus cursor, input and time (classic or poker).</summary>
    public interface IMatch
    {
        ITable Table { get; }
        Cursor Cursor { get; }
        int RestartCount { get; }
        void HandleInput(InputCommand command);
        void HandleClick(int index);
        void Tick(float deltaSeconds);
    }
}
