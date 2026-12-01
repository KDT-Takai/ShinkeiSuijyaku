using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>Combines the rules with the cursor, input commands, the CPU and the passage of time.</summary>
    public sealed class GameSession
    {
        public const float MismatchDelay = 1.0f;
        public const float CpuStepInterval = 0.6f;

        // Pre-notice and hold draws use their own streams so that layouts, CPU choices and each other's
        // results stay unchanged (002 research R1, 003 research R3).
        const int SakibareSeedSalt = 0x5AC1BA7E;
        const int HoryuSeedSalt = 0x40C1D7A3;

        readonly DeterministicRandom rng;
        readonly DeterministicRandom sakibareRng;
        readonly DeterministicRandom horyuRng;
        float mismatchTimer;
        float cpuTimer;
        SakibareKind? forcedSakibare;
        bool horyuForced;
        HoryuColor? forcedHoryu;

        // The second card held face down while its effects play (003 data-model PendingReveal).
        float pendingElapsed;
        HoryuColor? pendingHoryu;
        int pendingPlayer;
        bool horyuStarted;

        public GameSession(IReadOnlyList<PlayerKind> players, int seed, int[] initialLayout = null, EffectProfile profile = null,
            CpuLevel cpuLevel = CpuLevel.Strong)
        {
            rng = new DeterministicRandom(seed);
            sakibareRng = new DeterministicRandom(seed ^ SakibareSeedSalt);
            horyuRng = new DeterministicRandom(seed ^ HoryuSeedSalt);
            Game = new MemoryRules(players, initialLayout ?? Board.Shuffle(rng));
            Cursor = new Cursor();
            CpuLevel = cpuLevel;
            Memory = new CpuMemory(CpuLevels.Capacity(cpuLevel));
            Memory.Attach(Game);
            Profile = profile ?? EffectProfile.Off;
            Settings = new SettingsMenu(profile == null ? CustomMode.Off : CustomModes.Default);
            PendingIndex = -1;
            LastSakibareCard = -1;
            LastSakibarePlayer = -1;
            LastHoryuCard = -1;
            LastHoryuPlayer = -1;
        }

        public MemoryRules Game { get; }
        public Cursor Cursor { get; }
        public CpuMemory Memory { get; }
        /// <summary>CPU strength. Strong (unlimited memory) unless given, so 001 behaviour is unchanged.</summary>
        public CpuLevel CpuLevel { get; }
        public int RestartCount { get; private set; }

        /// <summary>The settings screen: custom mode and expectation display (002 FR-S09, 003 FR-H15〜FR-H17).</summary>
        public SettingsMenu Settings { get; private set; }

        /// <summary>
        /// Rates in use. Off unless given, so 001 behaviour is unchanged. Confirming a mode in the settings
        /// screen switches to that mode's profile (003 FR-H15).
        /// </summary>
        public EffectProfile Profile { get; private set; }

        /// <summary>Pre-notice rate (%) of the current profile.</summary>
        public int SakibareRate => Profile.SakibareRate;

        /// <summary>
        /// Shares one settings screen across matches (004 research R4): the session reads and changes the given
        /// menu, and uses its mode's profile.
        /// </summary>
        public void UseSettings(SettingsMenu menu)
        {
            Settings = menu;
            Profile = CustomModes.Profile(menu.Mode);
        }

        /// <summary>Restores saved settings (mode and expectation display) and uses that mode's profile.</summary>
        public void LoadSettings(CustomMode mode, bool showExpectation)
        {
            Settings = new SettingsMenu(mode, showExpectation);
            Profile = CustomModes.Profile(Settings.Mode);
        }

        // --- the held second card ---

        /// <summary>Position of the second card held face down while its effects play, or -1.</summary>
        public int PendingIndex { get; private set; }
        /// <summary>Pre-notice of the held card (None if it has none).</summary>
        public SakibareKind PendingKind { get; private set; }
        /// <summary>Seconds since the held card's effects started.</summary>
        public float PendingElapsed => pendingElapsed;

        bool IsHolding => PendingIndex >= 0;
        float SakibareStage => Sakibare.Duration(PendingKind);

        /// <summary>The pre-notice stage is playing (002 FR-S03).</summary>
        public bool IsSakibareActive => IsHolding && PendingKind != SakibareKind.None && pendingElapsed < SakibareStage;

        /// <summary>The hold stage is playing (after any pre-notice) (003 FR-H03).</summary>
        public bool IsHoryuActive => IsHolding && pendingHoryu.HasValue && pendingElapsed >= SakibareStage;

        /// <summary>Seconds into the hold stage.</summary>
        public float HoryuElapsed => IsHoryuActive ? pendingElapsed - SakibareStage : 0f;

        /// <summary>Colour the hold shows now (only meaningful while <see cref="IsHoryuActive"/>). Never the final colour early.</summary>
        public HoryuColor HoryuColor => IsHoryuActive ? Horyu.ColorAt(pendingHoryu.Value, HoryuElapsed) : HoryuColor.White;

        // --- records ---

        public SakibareKind LastSakibareKind { get; private set; }
        public int LastSakibareCard { get; private set; }
        public int LastSakibarePlayer { get; private set; }
        /// <summary>Pre-notices started so far. Not cleared by restart.</summary>
        public int SakibareCount { get; private set; }

        /// <summary>A hold has finished; its final colour is published only from then on (003 FR-H10).</summary>
        public bool HasLastHoryu { get; private set; }
        public HoryuColor LastHoryuColor { get; private set; }
        public int LastHoryuCard { get; private set; }
        public int LastHoryuPlayer { get; private set; }
        /// <summary>Holds started so far. Not cleared by restart.</summary>
        public int HoryuCount { get; private set; }

        /// <summary>Test hook: the next second-card pre-notice draw gives this result.</summary>
        internal void ForceNextSakibare(SakibareKind kind) => forcedSakibare = kind;

        /// <summary>Test hook: the next second-card hold draw gives this result (null = no hold).</summary>
        internal void ForceNextHoryu(HoryuColor? color)
        {
            horyuForced = true;
            forcedHoryu = color;
        }

        bool AcceptsHumanInput =>
            !IsHolding &&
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
                // While the settings screen is open, keys drive it and never the board (002 FR-S11).
                switch (command)
                {
                    case InputCommand.Up: Settings.Move(-1); break;
                    case InputCommand.Down: Settings.Move(1); break;
                    case InputCommand.Flip: ConfirmSetting(() => Settings.Confirm()); break;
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
        public void HandleSettingsClick(int row) => ConfirmSetting(() => Settings.SelectAt(row));

        /// <summary>Applies a confirm; a changed mode switches the profile from the next second card on.</summary>
        void ConfirmSetting(System.Action confirm)
        {
            var before = Settings.Mode;
            confirm();
            if (Settings.Mode != before) Profile = CustomModes.Profile(Settings.Mode);
        }

        public void Tick(float deltaSeconds)
        {
            if (IsHolding)
            {
                pendingElapsed += deltaSeconds;
                if (pendingHoryu.HasValue && !horyuStarted && pendingElapsed >= SakibareStage)
                {
                    StartHoryu();
                }
                if (pendingElapsed >= SakibareStage + HoryuStage)
                {
                    Reveal();
                }
                return;
            }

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

        float HoryuStage => pendingHoryu.HasValue ? Horyu.Duration(pendingHoryu.Value) : 0f;

        /// <summary>
        /// One path for every flip (keys, click, CPU). A second card draws a pre-notice, then a hold; if either
        /// fires, the card stays face down until both effects end (002 FR-S01〜S05, 003 FR-H01〜H07).
        /// </summary>
        void Flip(int index)
        {
            if (Game.Phase == TurnPhase.AwaitingSecond && Game.CanFlip(index))
            {
                bool wouldMatch = Game.WouldMatch(index);
                var kind = forcedSakibare ?? Sakibare.Draw(wouldMatch, Profile.SakibareRate, sakibareRng);
                forcedSakibare = null;
                var horyu = horyuForced ? forcedHoryu : Horyu.Draw(wouldMatch, Profile, horyuRng);
                horyuForced = false;
                forcedHoryu = null;

                if (kind != SakibareKind.None || horyu.HasValue)
                {
                    PendingIndex = index;
                    PendingKind = kind;
                    pendingHoryu = horyu;
                    pendingPlayer = Game.CurrentPlayer;
                    pendingElapsed = 0f;
                    horyuStarted = false;
                    if (kind != SakibareKind.None)
                    {
                        LastSakibareKind = kind;
                        LastSakibareCard = index;
                        LastSakibarePlayer = Game.CurrentPlayer;
                        SakibareCount++;
                    }
                    else
                    {
                        StartHoryu();
                    }
                    return;
                }
            }
            Game.TryFlip(index);
        }

        void StartHoryu()
        {
            horyuStarted = true;
            HoryuCount++;
        }

        void Reveal()
        {
            int index = PendingIndex;
            if (pendingHoryu.HasValue)
            {
                HasLastHoryu = true;
                LastHoryuColor = pendingHoryu.Value;
                LastHoryuCard = index;
                LastHoryuPlayer = pendingPlayer;
            }
            ClearPending();
            cpuTimer = 0f;
            Game.TryFlip(index);
        }

        void ClearPending()
        {
            PendingIndex = -1;
            PendingKind = SakibareKind.None;
            pendingHoryu = null;
            pendingElapsed = 0f;
            horyuStarted = false;
        }

        public void Restart()
        {
            Game.Reset(Board.Shuffle(rng));
            Cursor.Reset();
            Memory.Clear();
            ClearPending();
            mismatchTimer = 0f;
            cpuTimer = 0f;
            RestartCount++;
        }
    }
}
