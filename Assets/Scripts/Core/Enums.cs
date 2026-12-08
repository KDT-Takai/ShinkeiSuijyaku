namespace MemoryMatch.Core
{
    public enum CardState { FaceDown, FaceUp, Matched }

    public enum PlayerKind { Human, Cpu }

    /// <summary>CPU strength: how many recently seen cards it can keep in mind (001 v9 FR-016).</summary>
    public enum CpuLevel { Weak, Normal, Strong }

    /// <summary>ShowingReturn: 13衰弱, a second-card king was taken and the first card is shown before it turns back.</summary>
    public enum TurnPhase { AwaitingFirst, AwaitingSecond, ShowingMismatch, Cleared, ShowingReturn }

    /// <summary>Which two cards are taken: same rank (classic) or adding to 13, kings alone (13衰弱, 008).</summary>
    public enum PairRule { SameRank, SumThirteen }

    /// <summary>Call = 勝負 in poker (Enter); classic treats it as Flip.</summary>
    public enum InputCommand { Up, Down, Left, Right, Flip, Restart, Call }

    public enum FlipResult { Rejected, First, Match, Mismatch }
}
