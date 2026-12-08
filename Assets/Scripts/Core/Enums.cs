namespace MemoryMatch.Core
{
    public enum CardState { FaceDown, FaceUp, Matched }

    public enum PlayerKind { Human, Cpu }

    /// <summary>CPU strength: how many recently seen cards it can keep in mind (001 v9 FR-016).</summary>
    public enum CpuLevel { Weak, Normal, Strong }

    public enum TurnPhase { AwaitingFirst, AwaitingSecond, ShowingMismatch, Cleared }

    public enum InputCommand { Up, Down, Left, Right, Flip, Restart, ToggleSettings }

    public enum FlipResult { Rejected, First, Match, Mismatch }

    /// <summary>How long a missed pair stays face up before turning back (005 settings).</summary>
    public enum FlipBackSpeed { Fast, Normal, Slow }
}
