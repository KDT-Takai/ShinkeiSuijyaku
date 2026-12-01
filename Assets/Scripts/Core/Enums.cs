namespace MemoryMatch.Core
{
    public enum CardState { FaceDown, FaceUp, Matched }

    public enum PlayerKind { Human, Cpu }

    /// <summary>CPU strength: how many recently seen cards it can keep in mind (001 v9 FR-016).</summary>
    public enum CpuLevel { Weak, Normal, Strong }

    public enum TurnPhase { AwaitingFirst, AwaitingSecond, ShowingMismatch, Cleared }

    public enum InputCommand { Up, Down, Left, Right, Flip, Restart, ToggleSettings }

    public enum FlipResult { Rejected, First, Match, Mismatch }

    /// <summary>Pachinko-style pre-notice before the second card turns (002 FR-S02).</summary>
    public enum SakibareKind { None, Puchun, Pokyun }

    /// <summary>Hold-icon colours, lowest expectation first (003 FR-H04).</summary>
    public enum HoryuColor { White, Purple, Red, Gold, Gekiatsu }

    /// <summary>Effect tendency chosen in the settings screen, in display order (003 FR-H15).</summary>
    public enum CustomMode { Off, Normal, SakibareMode, SakiyomiChance, Merihari }
}
