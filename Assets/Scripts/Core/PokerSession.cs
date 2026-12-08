using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// ポーカー衰弱 with the cursor, input commands, the CPU and the passage of time (006 research R5).
    /// Same timing as the classic session: a bust stays face up for a moment, the CPU takes one step at a time.
    /// </summary>
    public sealed class PokerSession : IMatch
    {
        public const float BustDelay = GameSession.MismatchDelay;
        public const float CpuStepInterval = GameSession.CpuStepInterval;

        readonly DeterministicRandom rng;
        float bustTimer;
        float cpuTimer;

        public PokerSession(IReadOnlyList<PlayerKind> players, int seed, int[] initialLayout = null,
            CpuLevel cpuLevel = CpuLevel.Strong)
        {
            rng = new DeterministicRandom(seed);
            Game = new PokerRules(players, initialLayout ?? Board.Shuffle(rng));
            Cursor = new Cursor();
            CpuLevel = cpuLevel;
            Memory = new CpuMemory(CpuLevels.Capacity(cpuLevel));
            Memory.Attach(Game);
        }

        public PokerRules Game { get; }
        ITable IMatch.Table => Game;
        public Cursor Cursor { get; }
        public CpuMemory Memory { get; }
        public CpuLevel CpuLevel { get; }
        public int RestartCount { get; private set; }

        /// <summary>A human may act now: their turn, and no bust is being shown.</summary>
        public bool AcceptsHumanInput =>
            Game.CurrentPlayerKind == PlayerKind.Human && Game.Phase == PokerPhase.Flipping;

        public void HandleInput(InputCommand command)
        {
            if (command == InputCommand.Restart)
            {
                Restart();
                return;
            }
            if (!AcceptsHumanInput) return;

            switch (command)
            {
                case InputCommand.Up: Cursor.Move(0, -1); break;
                case InputCommand.Down: Cursor.Move(0, 1); break;
                case InputCommand.Left: Cursor.Move(-1, 0); break;
                case InputCommand.Right: Cursor.Move(1, 0); break;
                case InputCommand.Flip: Game.TryFlip(Cursor.Index); break;
                case InputCommand.Call: Game.Call(); break;
            }
        }

        /// <summary>Mouse click on a card: moves the cursor there and flips it (もう1枚).</summary>
        public void HandleClick(int index)
        {
            if (!AcceptsHumanInput || index < 0 || index >= Board.CardCount) return;
            Cursor.MoveTo(index);
            Game.TryFlip(index);
        }

        public void Tick(float deltaSeconds)
        {
            switch (Game.Phase)
            {
                case PokerPhase.ShowingBust:
                    bustTimer += deltaSeconds;
                    if (bustTimer >= BustDelay)
                    {
                        bustTimer = 0f;
                        cpuTimer = 0f;
                        Game.ResolveBust();
                    }
                    break;

                case PokerPhase.Flipping:
                    if (Game.CurrentPlayerKind != PlayerKind.Cpu) break;
                    cpuTimer += deltaSeconds;
                    if (cpuTimer >= CpuStepInterval)
                    {
                        cpuTimer = 0f;
                        int move = PokerCpuStrategy.Next(Game, Memory, rng);
                        if (move == PokerCpuStrategy.Call) Game.Call();
                        else Game.TryFlip(move);
                    }
                    break;
            }
        }

        public void Restart()
        {
            Game.Reset(Board.Shuffle(rng));
            Cursor.Reset();
            Memory.Clear();
            bustTimer = 0f;
            cpuTimer = 0f;
            RestartCount++;
        }
    }
}
