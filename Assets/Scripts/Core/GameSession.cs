using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>Combines the rules with the cursor, input commands, the CPU and the passage of time.</summary>
    public sealed class GameSession
    {
        public const float CpuStepInterval = 0.6f;

        readonly DeterministicRandom rng;
        float mismatchTimer;
        float cpuTimer;

        public GameSession(IReadOnlyList<PlayerKind> players, int seed, int[] initialLayout = null,
            CpuLevel cpuLevel = CpuLevel.Strong)
        {
            rng = new DeterministicRandom(seed);
            Game = new MemoryRules(players, initialLayout ?? Board.Shuffle(rng));
            Cursor = new Cursor();
            CpuLevel = cpuLevel;
            Memory = new CpuMemory(CpuLevels.Capacity(cpuLevel));
            Memory.Attach(Game);
            UseSettings(new SettingsMenu());
        }

        public MemoryRules Game { get; }
        public Cursor Cursor { get; }
        public CpuMemory Memory { get; }
        /// <summary>CPU strength. Strong (unlimited memory) unless given, so 001 behaviour is unchanged.</summary>
        public CpuLevel CpuLevel { get; }
        public int RestartCount { get; private set; }

        /// <summary>The settings screen: flip-back speed and miss penalty (005).</summary>
        public SettingsMenu Settings { get; private set; }

        /// <summary>Seconds a missed pair stays face up, from the settings.</summary>
        public float MismatchDelay => Settings.FlipBackDelay;

        /// <summary>
        /// Shares one settings screen across matches (004 research R4): the session reads and changes the given
        /// menu, and applies its miss penalty to the rules.
        /// </summary>
        public void UseSettings(SettingsMenu menu)
        {
            Settings = menu;
            Game.MissPenaltyEnabled = menu.MissPenalty;
        }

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
            if (command == InputCommand.ToggleSettings)
            {
                Settings.Toggle();
                return;
            }
            if (Settings.IsOpen)
            {
                // While the settings screen is open, keys drive it and never the board.
                switch (command)
                {
                    case InputCommand.Up: Settings.Move(-1); break;
                    case InputCommand.Down: Settings.Move(1); break;
                    case InputCommand.Flip: Settings.Confirm(); break;
                }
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
                case InputCommand.Flip: Flip(Cursor.Index); break;
            }
        }

        /// <summary>Mouse click on a card: moves the cursor there and flips it. Same turn rules as the keys.</summary>
        public void HandleClick(int index)
        {
            if (Settings.IsOpen || !AcceptsHumanInput || index < 0 || index >= Board.CardCount)
            {
                return;
            }
            Cursor.MoveTo(index);
            Flip(index);
        }

        /// <summary>Click on a row of the open settings screen.</summary>
        public void HandleSettingsClick(int row) => Settings.SelectAt(row);

        public void Tick(float deltaSeconds)
        {
            switch (Game.Phase)
            {
                case TurnPhase.ShowingMismatch:
                    mismatchTimer += deltaSeconds;
                    if (mismatchTimer >= MismatchDelay)
                    {
                        mismatchTimer = 0f;
                        cpuTimer = 0f;
                        Game.ResolveMismatch();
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

        /// <summary>One path for every flip (keys, click, CPU). The penalty setting applies from the next flip on.</summary>
        void Flip(int index)
        {
            Game.MissPenaltyEnabled = Settings.MissPenalty;
            Game.TryFlip(index);
        }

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
