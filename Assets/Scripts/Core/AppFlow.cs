using System.Collections.Generic;

namespace MemoryMatch.Core
{
    public enum AppScreen { Title, Setup, Playing, Paused, Rules }

    /// <summary>Call is Enter: 勝負 while playing ポーカー衰弱, the same as Confirm on menus (006 research R6).</summary>
    public enum AppInput { Up, Down, Left, Right, Confirm, Back, Restart, Call }

    public enum GameMode { Classic, Poker, Thirteen }

    /// <summary>Items of the menu that slides out from the right edge while playing (007 FR-E03).</summary>
    public enum SideItem { Rules, Restart, Title }

    /// <summary>What the caller should do after an input.</summary>
    public enum AppAction { None, PassToGame, StartMatch, Restart, QuitMatch }

    public enum SetupRow { Count, Seat1, Seat2, Seat3, Seat4, Level, Speed, Start, Back }

    /// <summary>
    /// Screens and menus around the match (004 FR-T01〜FR-T12): title, setup, how-to, playing and the pause menu,
    /// plus the choices on the result card. Menu screens never pass board input to the game.
    /// </summary>
    public sealed class AppFlow
    {
        public const int TitleItems = 4;   // クラシック / ポーカー衰弱 / 13衰弱 / ルール
        public const int ModeCount = 3;
        public const int PauseItems = 4;   // つづける / ルール / やり直す / タイトルへ
        public const int ResultItems = 2;  // もう一度 / タイトルへ

        int titleSelection;
        int setupSelection;
        int pauseSelection;
        int resultSelection;
        bool lastResultShown;
        // Where the rules screen goes back to: Playing or Paused (007 FR-E07).
        AppScreen rulesReturn = AppScreen.Playing;

        public AppFlow(MatchSetup classic, MatchSetup poker = null, MatchSetup thirteen = null)
        {
            ClassicSetup = classic;
            PokerSetup = poker ?? new MatchSetup(PokerRules.MinPlayers);
            ThirteenSetup = thirteen ?? new MatchSetup();
            Screen = AppScreen.Title;
        }

        public AppScreen Screen { get; private set; }
        /// <summary>The game chosen on the title (006 FR-P01).</summary>
        public GameMode Mode { get; private set; }

        /// <summary>The mode whose rules the rules screen shows.</summary>
        public GameMode RulesMode { get; private set; }

        /// <summary>The rules screen was opened from the title, so either mode's rules can be shown (←→ / tabs).</summary>
        public bool RulesFromTitle => Screen == AppScreen.Rules && rulesReturn == AppScreen.Title;
        public MatchSetup ClassicSetup { get; }
        public MatchSetup PokerSetup { get; }
        /// <summary>13衰弱 keeps its own setup too (008 FR-T03).</summary>
        public MatchSetup ThirteenSetup { get; }
        /// <summary>Setup of the chosen game; each game keeps its own (FR-P03).</summary>
        public MatchSetup Setup =>
            Mode == GameMode.Poker ? PokerSetup : Mode == GameMode.Thirteen ? ThirteenSetup : ClassicSetup;

        /// <summary>Rows of the setup screen for the current setup.</summary>
        public IReadOnlyList<SetupRow> SetupRows
        {
            get
            {
                var rows = new List<SetupRow> { SetupRow.Count };
                if (Setup.Solo)
                {
                    rows.Add(SetupRow.Start);
                    rows.Add(SetupRow.Back);
                    return rows;
                }
                for (int i = 0; i < Setup.PlayerCount; i++) rows.Add(SetupRow.Seat1 + i);
                rows.Add(SetupRow.Level);
                if (Setup.AllCpu) rows.Add(SetupRow.Speed);
                rows.Add(SetupRow.Start);
                rows.Add(SetupRow.Back);
                return rows;
            }
        }

        /// <summary>Highlighted item of the menu on screen (the result card's while it shows).</summary>
        public int Selection
        {
            get
            {
                switch (Screen)
                {
                    case AppScreen.Title: return titleSelection;
                    case AppScreen.Setup: return setupSelection;
                    case AppScreen.Paused: return pauseSelection;
                    case AppScreen.Playing: return lastResultShown ? resultSelection : 0;
                    default: return 0;
                }
            }
        }

        public AppAction Handle(AppInput input, bool resultShown)
        {
            lastResultShown = resultShown;
            if (input == AppInput.Call && (Screen != AppScreen.Playing || resultShown)) input = AppInput.Confirm;
            switch (Screen)
            {
                case AppScreen.Title: return OnTitle(input);
                case AppScreen.Setup: return OnSetup(input);
                case AppScreen.Paused: return OnPaused(input);
                case AppScreen.Rules:
                    if (input == AppInput.Confirm || input == AppInput.Back) Screen = rulesReturn;
                    else if (input == AppInput.Left) ShowRulesOf((GameMode)Clamp((int)RulesMode - 1, ModeCount));
                    else if (input == AppInput.Right) ShowRulesOf((GameMode)Clamp((int)RulesMode + 1, ModeCount));
                    return AppAction.None;
                default: return resultShown ? OnResult(input) : OnPlaying(input);
            }
        }

        /// <summary>
        /// A click on a menu row: select it and confirm. On a value row of the setup screen,
        /// <paramref name="step"/> -1 steps the value back (the "‹" side) and +1 forward.
        /// </summary>
        public AppAction Click(int row, bool resultShown, int step = 1)
        {
            if (!Point(row, resultShown)) return AppAction.None;
            if (Screen == AppScreen.Setup && step < 0) return Handle(AppInput.Left, resultShown);
            return Handle(AppInput.Confirm, resultShown);
        }

        /// <summary>
        /// The mouse is over a menu row: select it without confirming (hover). Returns false when the screen has
        /// no rows to point at.
        /// </summary>
        public bool Point(int row, bool resultShown)
        {
            lastResultShown = resultShown;
            switch (Screen)
            {
                case AppScreen.Title: titleSelection = Clamp(row, TitleItems); return true;
                case AppScreen.Setup: setupSelection = Clamp(row, SetupRows.Count); return true;
                case AppScreen.Rules: return true;
                case AppScreen.Paused: pauseSelection = Clamp(row, PauseItems); return true;
                case AppScreen.Playing:
                    if (!resultShown) return false;
                    resultSelection = Clamp(row, ResultItems);
                    return true;
                default: return false;
            }
        }

        /// <summary>
        /// An item of the right-edge menu (007 FR-E03). Only while playing with no result card; otherwise nothing.
        /// </summary>
        public AppAction Side(SideItem item, bool resultShown)
        {
            lastResultShown = resultShown;
            if (Screen != AppScreen.Playing || resultShown) return AppAction.None;
            switch (item)
            {
                case SideItem.Rules:
                    OpenRules(AppScreen.Playing, Mode);
                    return AppAction.None;
                case SideItem.Restart:
                    resultSelection = 0;
                    return AppAction.Restart;
                default:
                    Screen = AppScreen.Title;
                    return AppAction.QuitMatch;
            }
        }

        /// <summary>Shows another mode's rules; only when the rules were opened from the title.</summary>
        public void ShowRulesOf(GameMode mode)
        {
            if (RulesFromTitle) RulesMode = mode;
        }

        void OpenRules(AppScreen back, GameMode mode)
        {
            rulesReturn = back;
            RulesMode = mode;
            Screen = AppScreen.Rules;
        }

        AppAction OnTitle(AppInput input)
        {
            switch (input)
            {
                case AppInput.Up: titleSelection = Clamp(titleSelection - 1, TitleItems); break;
                case AppInput.Down: titleSelection = Clamp(titleSelection + 1, TitleItems); break;
                // The four choices sit side by side.
                case AppInput.Left: titleSelection = Clamp(titleSelection - 1, TitleItems); break;
                case AppInput.Right: titleSelection = Clamp(titleSelection + 1, TitleItems); break;
                case AppInput.Confirm:
                    if (titleSelection < ModeCount)
                    {
                        Mode = (GameMode)titleSelection;
                        Screen = AppScreen.Setup;
                        setupSelection = 0;
                    }
                    else OpenRules(AppScreen.Title, GameMode.Classic);
                    break;
            }
            return AppAction.None;
        }

        AppAction OnSetup(AppInput input)
        {
            var rows = SetupRows;
            setupSelection = Clamp(setupSelection, rows.Count);
            var row = rows[setupSelection];
            switch (input)
            {
                case AppInput.Up: setupSelection = Clamp(setupSelection - 1, rows.Count); break;
                case AppInput.Down: setupSelection = Clamp(setupSelection + 1, rows.Count); break;
                case AppInput.Left: Change(row, -1); break;
                case AppInput.Right: Change(row, 1); break;
                case AppInput.Back: Screen = AppScreen.Title; break;
                case AppInput.Confirm:
                    if (row == SetupRow.Start)
                    {
                        Screen = AppScreen.Playing;
                        resultSelection = 0;
                        return AppAction.StartMatch;
                    }
                    if (row == SetupRow.Back) Screen = AppScreen.Title;
                    else Change(row, 1);
                    break;
            }
            setupSelection = Clamp(setupSelection, SetupRows.Count);
            return AppAction.None;
        }

        /// <summary>How many choices a setup row offers (0 for Start and Back).</summary>
        public int OptionCount(SetupRow row)
        {
            switch (row)
            {
                case SetupRow.Count: return MatchSetup.MaxPlayers - Setup.MinCount + 1;
                case SetupRow.Seat1: case SetupRow.Seat2: case SetupRow.Seat3: case SetupRow.Seat4: return 2;
                case SetupRow.Level: return 3;
                case SetupRow.Speed: return MatchSetup.Speeds.Count;
                default: return 0;
            }
        }

        /// <summary>Which choice of a setup row is current (seats: 0 human, 1 CPU).</summary>
        public int OptionIndex(SetupRow row)
        {
            switch (row)
            {
                case SetupRow.Count: return Setup.PlayerCount - Setup.MinCount;
                case SetupRow.Seat1: case SetupRow.Seat2: case SetupRow.Seat3: case SetupRow.Seat4:
                    return Setup.Seat(row - SetupRow.Seat1) == PlayerKind.Human ? 0 : 1;
                case SetupRow.Level: return (int)Setup.CpuLevel;
                case SetupRow.Speed:
                    for (int i = 0; i < MatchSetup.Speeds.Count; i++) if (MatchSetup.Speeds[i] == Setup.SpectateSpeed) return i;
                    return 0;
                default: return -1;
            }
        }

        /// <summary>A click on one choice of a setup row: selects the row and sets that choice.</summary>
        public void Choose(int row, int option)
        {
            if (Screen != AppScreen.Setup || !Point(row, false)) return;
            var setupRow = SetupRows[setupSelection];
            if (option < 0 || option >= OptionCount(setupRow)) return;
            int delta = option - OptionIndex(setupRow);
            if (delta != 0) Change(setupRow, delta);
            setupSelection = Clamp(setupSelection, SetupRows.Count);
        }

        void Change(SetupRow row, int delta)
        {
            switch (row)
            {
                case SetupRow.Count: Setup.ChangeCount(delta); break;
                case SetupRow.Seat1: case SetupRow.Seat2: case SetupRow.Seat3: case SetupRow.Seat4:
                    Setup.ToggleSeat(row - SetupRow.Seat1); break;
                case SetupRow.Level: Setup.ChangeLevel(delta); break;
                case SetupRow.Speed: Setup.ChangeSpeed(delta); break;
            }
        }

        AppAction OnPlaying(AppInput input)
        {
            if (input == AppInput.Back)
            {
                Screen = AppScreen.Paused;
                pauseSelection = 0;
                return AppAction.None;
            }
            return AppAction.PassToGame;
        }

        AppAction OnPaused(AppInput input)
        {
            switch (input)
            {
                case AppInput.Up: pauseSelection = Clamp(pauseSelection - 1, PauseItems); break;
                case AppInput.Down: pauseSelection = Clamp(pauseSelection + 1, PauseItems); break;
                case AppInput.Back: Screen = AppScreen.Playing; break;
                case AppInput.Confirm:
                    if (pauseSelection == 0) { Screen = AppScreen.Playing; }
                    else if (pauseSelection == 1) { OpenRules(AppScreen.Paused, Mode); }
                    else if (pauseSelection == 2) { Screen = AppScreen.Playing; resultSelection = 0; return AppAction.Restart; }
                    else { Screen = AppScreen.Title; return AppAction.QuitMatch; }
                    break;
            }
            return AppAction.None;
        }

        AppAction OnResult(AppInput input)
        {
            switch (input)
            {
                case AppInput.Up: case AppInput.Left: resultSelection = Clamp(resultSelection - 1, ResultItems); break;
                case AppInput.Down: case AppInput.Right: resultSelection = Clamp(resultSelection + 1, ResultItems); break;
                case AppInput.Restart: resultSelection = 0; return AppAction.Restart;
                case AppInput.Confirm:
                    if (resultSelection == 0) return AppAction.Restart;
                    resultSelection = 0;
                    Screen = AppScreen.Title;
                    return AppAction.QuitMatch;
            }
            return AppAction.None;
        }

        static int Clamp(int v, int count) => v < 0 ? 0 : v >= count ? count - 1 : v;
    }
}
