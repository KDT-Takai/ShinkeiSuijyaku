namespace MemoryMatch.Core
{
    public enum CardState { FaceDown, FaceUp, Matched }

    public enum PlayerKind { Human, Cpu }

    /// <summary>CPU strength: how many recently seen cards it can keep in mind (001 v9 FR-016).</summary>
    public enum CpuLevel { Weak, Normal, Strong }

    public enum TurnPhase { AwaitingFirst, AwaitingSecond, ShowingMismatch, Cleared }

    /// <summary>Call = 勝負 in poker (Enter); classic treats it as Flip.</summary>
    public enum InputCommand { Up, Down, Left, Right, Flip, Restart, Call }

    public enum FlipResult { Rejected, First, Match, Mismatch }
}
