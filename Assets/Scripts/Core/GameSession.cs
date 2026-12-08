using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>Combines the rules with the cursor, input commands, the CPU and the passage of time.</summary>
    public sealed class GameSession : IMatch
    {
        public const float MismatchDelay = 1.0f;
        public const float CpuStepInterval = 0.6f;

        readonly DeterministicRandom rng;
        float mismatchTimer;
        float cpuTimer;

        public GameSession(IReadOnlyList<PlayerKind> players, int seed, int[] initialLayout = null,
            CpuLevel cpuLevel = CpuLevel.Strong, PairRule pairRule = PairRule.SameRank)
        {
            rng = new DeterministicRandom(seed);
            Game = new MemoryRules(players, initialLayout ?? Board.Shuffle(rng), pairRule);
            Cursor = new Cursor();
            CpuLevel = cpuLevel;
            Memory = new CpuMemory(CpuLevels.Capacity(cpuLevel));
            Memory.Attach(Game);
        }

        public MemoryRules Game { get; }
        ITable IMatch.Table => Game;
        public Cursor Cursor { get; }
        public CpuMemory Memory { get; }
        /// <summary>CPU strength. Strong (unlimited memory) unless given, so 001 behaviour is unchanged.</summary>
        public CpuLevel CpuLevel { get; }
        public int RestartCount { get; private set; }

        bool AcceptsHumanInput =>
            Game.CurrentPlayerKind == PlayerKind.Human &&
            (Game.Phase == TurnPhase.AwaitingFirst || Game.Phase == TurnPhase.AwaitingSecond);

        public void HandleInput(InputCommand command)
        {
            if (command == InputCommand.Restart)
            {
                Restart();
                return;
            }
            if (!AcceptsHumanInput)
            {
                return;
            }

            switch (command)
            {
                case InputCommand.Up: Cursor.Move(0, -1); break;
                case InputCommand.Down: Cursor.Move(0, 1); break;
                case InputCommand.Left: Cursor.Move(-1, 0); break;
                case InputCommand.Right: Cursor.Move(1, 0); break;
                case InputCommand.Flip:
                case InputCommand.Call: Flip(Cursor.Index); break;
            }
        }

        /// <summary>Mouse click on a card: moves the cursor there and flips it. Same turn rules as the keys.</summary>
        public void HandleClick(int index)
        {
            if (!AcceptsHumanInput || index < 0 || index >= Board.CardCount)
            {
                return;
            }
            Cursor.MoveTo(index);
            Flip(index);
        }

        public void Tick(float deltaSeconds)
        {
            switch (Game.Phase)
            {
                case TurnPhase.ShowingMismatch:
                case TurnPhase.ShowingReturn:
                    mismatchTimer += deltaSeconds;
                    if (mismatchTimer >= MismatchDelay)
                    {
                        mismatchTimer = 0f;
                        cpuTimer = 0f;
                        if (Game.Phase == TurnPhase.ShowingReturn) Game.ResolveReturn();
                        else Game.ResolveMismatch();
                    }
                    break;

                case TurnPhase.AwaitingFirst:
                case TurnPhase.AwaitingSecond:
                    if (Game.CurrentPlayerKind == PlayerKind.Cpu)
                    {
                        cpuTimer += deltaSeconds;
                        if (cpuTimer >= CpuStepInterval)
                        {
                            cpuTimer = 0f;
                            Flip(CpuStrategy.Choose(Game, Memory, rng));
                        }
                    }
                    break;
            }
        }

        /// <summary>One path for every flip (keys, click, CPU).</summary>
        void Flip(int index) => Game.TryFlip(index);

        public void Restart()
        {
            Game.Reset(Board.Shuffle(rng));
            Cursor.Reset();
            Memory.Clear();
            mismatchTimer = 0f;
            cpuTimer = 0f;
            RestartCount++;
        }
    }
}
