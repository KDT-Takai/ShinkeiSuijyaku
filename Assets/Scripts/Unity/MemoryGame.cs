using System;
using System.Collections.Generic;
using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Unity side of the game (on the "Game" object): turns keys into commands, passes time to the
    /// Core session, drives the table views and publishes state for unity-cli (contracts/game-state.md).
    /// Holds no rules.
    /// </summary>
    public sealed class MemoryGame : MonoBehaviour
    {
        const float ResultDelay = 1.4f;
        const float SeatY = 4.75f;
        /// <summary>The last match setup (004 FR-T06).</summary>
        public const string MatchSetupKey = "MemoryMatch.MatchSetup";
        /// <summary>The last ポーカー衰弱 setup and the solo best (006 contracts/poker-state.md).</summary>
        public const string PokerSetupKey = "MemoryMatch.PokerSetup";
        public const string ThirteenSetupKey = "MemoryMatch.ThirteenSetup";
        public const string PokerBestKey = "MemoryMatch.PokerBest";
        const float HandFlashTime = 1.6f;


        [Header("Setup（モード・人数・席・CPU の強さはタイトルから選ぶ。シード固定は検証用）")]
        public bool useFixedSeed;
        public int seed = 12345;

        [Header("Views")]
        public CardView[] cards = new CardView[Board.CardCount];
        public CursorView cursor;
        public SeatView[] seats = new SeatView[MemoryRules.MaxPlayers];
        public TurnLine turnLine;
        public ResultCardView resultCard;
        public TextMesh info;
        public MenuView menuView;
        public SideMenuView sideMenu;
        public PokerBarView pokerBar;

        [Header("State (read-only, for unity-cli)")]
        public string configError = "";
        public int seedInUse;
        public string phase = "";
        public int currentPlayer;
        public bool currentPlayerIsCpu;
        public string cardStatesText = "";
        public string visibleCardsText = "";
        public string scoresText = "";
        public string pairsText = "";
        public string missesText = "";
        public int matchedPairs;
        public int totalMisses;
        public bool isCleared;
        public string winnersText = "";
        public int cursorIndex;
        public int restartCount;
        public string lastEffect = "";
        public int effectCount;
        public string turnLabel = "";
        public string pileText = "";
        public int cardsInMotion;
        public bool resultPanelVisible;
        public string screen = "";
        public int menuSelection;
        public string setupText = "";
        public bool spectating;
        public int speed = 1;
        // 006 contracts/poker-state.md
        public string mode = "";
        public string turnCardsText = "";
        public string handName = "";
        public string pokerPhase = "";
        public int burstsLeft = -1;
        public int bestScore;
        public bool newBest;
        public string handsText = "";
        // 007
        public bool sideMenuOpen;

        readonly List<InputAction> actions = new List<InputAction>();
        // Keys and clicks arrive from Input System callbacks; they are applied in order in Update.
        readonly Queue<Action> pendingCommands = new Queue<Action>();
        IMatch match;
        AppFlow app;
        BoardSnapshot previous;
        float resultTimer = -1f;
        Vector2 lastPointer;
        bool pointerSeen;
        Vector2? pointerWorld;
        int pokerHover = -1;
        string flashText = "";
        float flashTimer;

        GameSession Classic => match as GameSession;
        PokerSession Poker => match as PokerSession;
        bool Thirteen => Classic != null && Classic.Game.Rule == PairRule.SumThirteen;
        ITable Table => match.Table;

        void Awake()
        {
            app = new AppFlow(MatchSetup.Parse(PlayerPrefs.GetString(MatchSetupKey, "")),
                MatchSetup.Parse(PlayerPrefs.GetString(PokerSetupKey, ""), PokerRules.MinPlayers),
                MatchSetup.Parse(PlayerPrefs.GetString(ThirteenSetupKey, "")));
            bestScore = PlayerPrefs.GetInt(PokerBestKey, 0);
            NewMatch();
            Publish();
        }

        /// <summary>A fresh match from the current setup (004 FR-T07): new session, table and seats reset.</summary>
        void NewMatch()
        {
            var setup = app.Setup;
            seedInUse = useFixedSeed ? seed : Environment.TickCount;
            match = app.Mode == GameMode.Poker
                ? new PokerSession(setup.Players(), seedInUse, cpuLevel: setup.CpuLevel)
                : (IMatch)new GameSession(setup.Players(), seedInUse, cpuLevel: setup.CpuLevel,
                    pairRule: app.Mode == GameMode.Thirteen ? PairRule.SumThirteen : PairRule.SameRank);
            configError = "";
            newBest = false;
            flashTimer = 0f;

            resultTimer = -1f;
            if (resultCard != null) resultCard.Hide();
            foreach (var seat in seats) if (seat != null) seat.ResetPile();
            LayoutSeats();
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null) cards[i].Snap(Table.States[i], Table.VisibleCard(i));
            }
            previous = Capture();
        }

        void OnEnable()
        {
            Bind("<Keyboard>/upArrow", AppInput.Up);
            Bind("<Keyboard>/downArrow", AppInput.Down);
            Bind("<Keyboard>/leftArrow", AppInput.Left);
            Bind("<Keyboard>/rightArrow", AppInput.Right);
            Bind("<Keyboard>/space", AppInput.Confirm);
            Bind("<Keyboard>/enter", AppInput.Call);
            Bind("<Keyboard>/numpadEnter", AppInput.Call);
            Bind("<Keyboard>/escape", AppInput.Back);
            Bind("<Keyboard>/r", AppInput.Restart);

            var click = new InputAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            click.AddBinding("<Touchscreen>/primaryTouch/press");
            click.performed += OnClick;
            click.Enable();
            actions.Add(click);
        }

        void OnClick(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Pointer pointer) || Camera.main == null) return;
            Vector2 screenPoint = pointer.position.ReadValue();
            Vector2 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -Camera.main.transform.position.z));
            pendingCommands.Enqueue(() => HandleClickAt(screenPoint, world));
        }

        bool ResultShown => resultCard != null && resultCard.Visible;

        void HandleClickAt(Vector2 screenPoint, Vector2 world)
        {
            if (app.Screen != AppScreen.Playing)
            {
                var tab = menuView != null ? menuView.RulesTabAt(world) : null;
                if (tab != null)
                {
                    app.ShowRulesOf(tab.Value);
                    return;
                }
                int choice = -1;
                int setupRow = menuView != null ? menuView.SetupHitAt(world, out choice) : -1;
                if (setupRow >= 0 && choice >= 0)
                {
                    app.Choose(setupRow, choice);
                    return;
                }
                int row = menuView != null ? menuView.RowAt(world) : -1;
                if (row >= 0) Apply(app.Click(row, false, menuView.StepAt(world)), AppInput.Confirm);
                return;
            }
            if (ResultShown)
            {
                int option = resultCard.OptionAt(world);
                if (option >= 0) Apply(app.Click(option, true), AppInput.Confirm);
                return;
            }
            // The right-edge menu takes every click on it, so cards under it never flip (007 FR-E04).
            if (sideMenu != null && sideMenu.Covers(world))
            {
                int item = sideMenu.ItemAt(world);
                if (item >= 0) Apply(app.Side(SideMenuView.ToItem(item), false), AppInput.Confirm);
                return;
            }
            int button = pokerBar != null ? pokerBar.ButtonAt(world) : -1;
            if (button >= 0)
            {
                match.HandleInput(button == PokerBarView.CallButton ? InputCommand.Call : InputCommand.Flip);
                return;
            }
            int index = CardAt(screenPoint);
            if (index >= 0) match.HandleClick(index);
        }

        void HandleKey(AppInput input) => Apply(app.Handle(input, ResultShown), input);

        /// <summary>
        /// Mouse hover: when the pointer moves, the menu row or result option under it becomes the selection, as
        /// the arrow keys would make it. Only on movement, so a still mouse never fights the keys.
        /// </summary>
        void TrackPointer()
        {
            var mouse = Mouse.current;
            var camera = Camera.main;
            pointerWorld = null;
            if (mouse == null || camera == null) return;
            Vector2 screenPoint = mouse.position.ReadValue();
            Vector2 world = camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -camera.transform.position.z));
            pointerWorld = world;
            bool onSide = sideMenu != null && sideMenu.Covers(world);
            pokerHover = pokerBar != null && !onSide ? pokerBar.ButtonAt(world) : -1;
            bool moved = pointerSeen && (screenPoint - lastPointer).sqrMagnitude > 0.01f;
            lastPointer = screenPoint;
            pointerSeen = true;
            if (!moved) return;

            if (app.Screen != AppScreen.Playing)
            {
                int row = menuView != null ? menuView.RowAt(world) : -1;
                if (row >= 0) app.Point(row, false);
            }
            else if (ResultShown)
            {
                int option = resultCard.OptionAt(world);
                if (option >= 0) app.Point(option, true);
            }
        }

        static string SetupKey(GameMode mode) =>
            mode == GameMode.Poker ? PokerSetupKey : mode == GameMode.Thirteen ? ThirteenSetupKey : MatchSetupKey;

        void Apply(AppAction action, AppInput input)
        {
            switch (action)
            {
                case AppAction.PassToGame: match.HandleInput(ToCommand(input)); break;
                case AppAction.StartMatch:
                    PlayerPrefs.SetString(SetupKey(app.Mode), app.Setup.Serialize());
                    PlayerPrefs.Save();
                    NewMatch();
                    break;
                case AppAction.Restart: match.HandleInput(InputCommand.Restart); break;
                case AppAction.QuitMatch:
                    resultTimer = -1f;
                    if (resultCard != null) resultCard.Hide();
                    break;
            }
        }

        static InputCommand ToCommand(AppInput input)
        {
            switch (input)
            {
                case AppInput.Up: return InputCommand.Up;
                case AppInput.Down: return InputCommand.Down;
                case AppInput.Left: return InputCommand.Left;
                case AppInput.Right: return InputCommand.Right;
                case AppInput.Restart: return InputCommand.Restart;
                case AppInput.Call: return InputCommand.Call;
                default: return InputCommand.Flip;
            }
        }

        /// <summary>Card index under a screen point, or -1. Hit-tests each card's place on the table.</summary>
        int CardAt(Vector2 screenPoint)
        {
            var camera = Camera.main;
            if (camera == null) return -1;
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -camera.transform.position.z));
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                Vector3 p = cards[i].transform.position;
                if (Mathf.Abs(world.x - p.x) <= CardView.Width / 2f && Mathf.Abs(world.y - p.y) <= CardView.Height / 2f)
                {
                    return i;
                }
            }
            return -1;
        }

        void OnDisable()
        {
            foreach (var action in actions)
            {
                action.Disable();
                action.Dispose();
            }
            actions.Clear();
            pendingCommands.Clear();
        }

        void Update()
        {
            if (match == null)
            {
                if (info != null) info.text = "設定エラー：" + configError;
                return;
            }

            while (pendingCommands.Count > 0) pendingCommands.Dequeue()();

            // Spectating speed and pause act on the game's time (004 research R3).
            bool playing = app.Screen == AppScreen.Playing;
            bool stopped = app.Screen == AppScreen.Paused || app.Screen == AppScreen.Rules;
            Time.timeScale = playing ? app.Setup.EffectiveSpeed : stopped ? 0f : 1f;
            if (playing) match.Tick(Time.deltaTime);
            if (flashTimer > 0f) flashTimer -= Time.deltaTime;

            var now = Capture();
            foreach (var e in BoardEventDetector.Diff(previous, now)) Handle(e);
            previous = now;

            if (resultTimer >= 0f)
            {
                resultTimer += Time.deltaTime;
                if (resultTimer >= ResultDelay)
                {
                    resultTimer = -1f;
                    ShowResult();
                }
            }

            TrackPointer();
            if (menuView != null) menuView.Show(app);
            if (sideMenu != null) sideMenu.Tick(playing && !ResultShown, pointerWorld);
            if (resultCard != null && ResultShown) resultCard.SetSelection(app.Selection);

            Render();
            Publish();
        }

        BoardSnapshot Capture() => BoardSnapshot.From(Table, match.RestartCount);

        void Bind(string binding, AppInput input)
        {
            var action = new InputAction(binding, InputActionType.Button, binding);
            action.performed += _ => pendingCommands.Enqueue(() => HandleKey(input));
            action.Enable();
            actions.Add(action);
        }

        void Handle(BoardEvent e)
        {
            lastEffect = e.Describe();
            effectCount++;
            var rules = Table;
            switch (e.Kind)
            {
                case BoardEventKind.Restarted:
                    resultTimer = -1f;
                    newBest = false;
                    flashTimer = 0f;
                    if (resultCard != null) resultCard.Hide();
                    foreach (var seat in seats) if (seat != null) seat.ResetPile();
                    for (int i = 0; i < cards.Length; i++)
                    {
                        if (cards[i] != null) cards[i].Snap(rules.States[i], rules.VisibleCard(i));
                    }
                    break;

                case BoardEventKind.Matched:
                {
                    var seat = seats[e.Player];
                    for (int k = 0; k < e.Indexes.Count; k++)
                    {
                        int card = rules.VisibleCard(e.Indexes[k]);
                        cards[e.Indexes[k]].FlyTo(seat.PileAnchor, 0.45f + 0.1f * k, () => seat.AddToPile(card));
                    }
                    if (Poker != null) Flash($"{PokerHands.DisplayName(Poker.Game.LastHand)}　+{e.ScoreDelta}");
                    break;
                }

                case BoardEventKind.Missed:
                {
                    if (Poker != null) Flash("バースト");
                    break;
                }

                case BoardEventKind.Cleared:
                    resultTimer = 0f;
                    if (Poker != null && Poker.Game.IsSolo) SaveBest(Poker.Game.Scores[0]);
                    break;
            }
        }

        void Flash(string text)
        {
            flashText = text;
            flashTimer = HandFlashTime;
        }

        /// <summary>The solo best (006 FR-P17, FR-P18): kept when beaten, a tie does not count.</summary>
        void SaveBest(int score)
        {
            newBest = PokerHands.IsNewBest(bestScore, score);
            if (!newBest) return;
            bestScore = score;
            PlayerPrefs.SetInt(PokerBestKey, bestScore);
            PlayerPrefs.Save();
        }

        void ShowResult()
        {
            var rules = Table;
            var places = Ranking.Places(rules.Scores);
            var rows = new List<ResultCardView.Row>();
            foreach (int p in Ranking.Order(rules.Scores))
            {
                rows.Add(new ResultCardView.Row
                {
                    Place = places[p],
                    Name = $"{PlayerName(p)}　{KindName(p)}",
                    Score = rules.Scores[p],
                    Pairs = Thirteen ? Classic.Game.CardsTaken[p] : rules.Taken[p],
                    Color = PlayerColor(p),
                });
            }
            string heading;
            if (Poker != null && Poker.Game.IsSolo) heading = newBest ? "自己ベスト更新！" : $"自己ベスト　{bestScore}";
            else if (rules.Winners.Count > 1) heading = "引き分け";
            else heading = $"{PlayerName(rules.Winners[0])}（{KindName(rules.Winners[0])}）の勝ち";
            if (resultCard != null) resultCard.Show(heading, rows, Poker != null ? "役" : Thirteen ? "枚" : "組");
        }

        void LayoutSeats()
        {
            int count = match != null ? Table.Players.Count : 0;
            float spacing = count <= 2 ? 8.4f : count == 3 ? 6.0f : 4.7f;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null) continue;
                bool used = i < count;
                seats[i].gameObject.SetActive(used);
                if (used) seats[i].transform.position = new Vector3((i - (count - 1) / 2f) * spacing, SeatY, 0f);
            }
        }

        void Render()
        {
            var rules = Table;
            for (int i = 0; i < cards.Length && i < Board.CardCount; i++)
            {
                if (cards[i] != null) cards[i].Render(rules.States[i], rules.VisibleCard(i));
            }

            if (cursor != null && cards[match.Cursor.Index] != null)
            {
                cursor.MoveTo(cards[match.Cursor.Index].transform.position);
                cursor.SetVisible(!rules.IsFinished);
            }

            var poker = Poker != null ? Poker.Game : null;
            for (int i = 0; i < seats.Length && i < rules.Players.Count; i++)
            {
                if (seats[i] == null) continue;
                bool isCurrent = i == rules.CurrentPlayer && !rules.IsFinished;
                string note = poker == null ? $"ミス {Classic.Game.Misses[i]}"
                    : poker.IsSolo ? $"バースト残り {poker.BurstsLeft}" : "";
                seats[i].Set(PlayerColor(i), PlayerName(i), KindName(i), rules.Scores[i], note,
                    isCurrent, isCurrent && rules.Players[i] == PlayerKind.Cpu,
                    poker != null ? $"{rules.Taken[i]} 役" : Thirteen ? $"{Classic.Game.CardsTaken[i]} 枚" : null);
            }

            if (turnLine != null && seats[rules.CurrentPlayer] != null)
            {
                turnLine.MoveTo(seats[rules.CurrentPlayer].transform.position + new Vector3(0f, -1.12f, 0f));
                // One player has no turns to point at.
                turnLine.SetVisible(!rules.IsFinished && rules.Players.Count > 1);
            }

            if (info != null)
            {
                info.text = poker != null || rules.IsFinished ? "" : Thirteen
                    ? $"残り　{Board.CardCount - Classic.Game.TakenCards}　枚"
                    : $"残り　{Board.PairCount - Classic.Game.MatchedPairs}　組";
            }

            if (pokerBar != null)
            {
                bool show = poker != null && app.Screen == AppScreen.Playing && !rules.IsFinished;
                string text = "";
                if (poker != null)
                {
                    if (poker.TurnCards.Count >= PokerHands.MinCards) text = PokerHands.DisplayName(poker.CurrentHand);
                    else if (flashTimer > 0f) text = flashText;
                    if (poker.Phase == PokerPhase.ShowingBust) text = "バースト";
                }
                bool buttons = show && Poker.AcceptsHumanInput && poker.TurnCards.Count > 0;
                pokerBar.Show(show, text, buttons, poker != null && poker.CanCall, pokerHover);
            }
        }

        void Publish()
        {
            if (match == null)
            {
                phase = "ConfigError";
                return;
            }

            var rules = Table;
            var poker = Poker != null ? Poker.Game : null;
            phase = poker != null ? poker.Phase.ToString() : Classic.Game.Phase.ToString();
            currentPlayer = rules.CurrentPlayer + 1;
            currentPlayerIsCpu = rules.CurrentPlayerKind == PlayerKind.Cpu;

            var states = new string[Board.CardCount];
            var codes = new string[Board.CardCount];
            for (int i = 0; i < Board.CardCount; i++)
            {
                states[i] = rules.States[i].ToString();
                int card = rules.VisibleCard(i);
                codes[i] = card < 0 ? "-" : Card.Code(card);
            }
            cardStatesText = string.Join(",", states);
            visibleCardsText = string.Join(",", codes);
            scoresText = string.Join(",", rules.Scores);
            pairsText = string.Join(",", rules.Taken);
            missesText = poker == null ? string.Join(",", Classic.Game.Misses) : "";
            matchedPairs = poker == null ? Classic.Game.MatchedPairs : 0;
            totalMisses = poker == null ? Classic.Game.TotalMisses : 0;
            isCleared = rules.IsFinished;

            var winners = new List<int>();
            foreach (int w in rules.Winners) winners.Add(w + 1);
            winnersText = string.Join(",", winners);

            cursorIndex = match.Cursor.Index;
            restartCount = match.RestartCount;
            turnLabel = rules.IsFinished
                ? ""
                : $"{PlayerName(rules.CurrentPlayer)} " + (currentPlayerIsCpu ? "考え中" : "あなたの番");

            var piles = new List<int>();
            for (int i = 0; i < rules.Players.Count; i++) piles.Add(seats[i] != null ? seats[i].PilePairs : 0);
            pileText = string.Join(",", piles);

            int moving = 0;
            foreach (var c in cards) if (c != null && c.IsMoving) moving++;
            cardsInMotion = moving;
            resultPanelVisible = resultCard != null && resultCard.Visible;

            // 004 contracts/app-state.md
            screen = app.Screen.ToString();
            menuSelection = app.Selection;
            var setup = app.Setup;
            var used = new List<string>();
            foreach (var kind in setup.Players()) used.Add(kind == PlayerKind.Human ? "H" : "C");
            setupText = $"{setup.PlayerCount}|{string.Join(",", used)}|{setup.CpuLevel}|x{setup.EffectiveSpeed}";
            spectating = setup.AllCpu && (app.Screen == AppScreen.Playing || app.Screen == AppScreen.Paused);
            speed = setup.EffectiveSpeed;

            // 006 contracts/poker-state.md
            mode = app.Mode.ToString();
            sideMenuOpen = sideMenu != null && sideMenu.IsOpen;
            turnCardsText = string.Join(",", rules.TurnCards);
            handName = poker == null || poker.TurnCards.Count < PokerHands.MinCards ? "" : poker.CurrentHand.ToString();
            pokerPhase = poker == null ? "" : poker.Phase.ToString();
            burstsLeft = poker == null ? -1 : poker.BurstsLeft;
            handsText = poker == null ? "" : string.Join(",", poker.Hands);

        }

        string PlayerName(int index) => $"P{index + 1}";

        string KindName(int index) => Table.Players[index] == PlayerKind.Cpu ? "CPU" : "人間";

        static Color PlayerColor(int index) => Palette.Players[index % Palette.Players.Length];
    }
}
