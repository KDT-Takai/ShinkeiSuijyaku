namespace MemoryMatch.Core
{
    public enum CardState { FaceDown, FaceUp, Matched }

    public enum PlayerKind { Human, Cpu }

    public enum TurnPhase { AwaitingFirst, AwaitingSecond, ShowingMismatch, Cleared }

    public enum InputCommand { Up, Down, Left, Right, Flip, Restart }

    public enum FlipResult { Rejected, First, Match, Mismatch }
}
