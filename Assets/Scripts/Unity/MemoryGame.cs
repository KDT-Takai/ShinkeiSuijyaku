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

        const string PlayHelp = "矢印キー　移動　　·　　Space／クリック　めくる　　·　　R　やり直し　　·　　Esc　メニュー";

        [Header("Setup（人数・席・CPU の強さはタイトルの「はじめる」で選ぶ。シード固定は検証用）")]
        public bool useFixedSeed;
        public int seed = 12345;

        [Header("Views")]
        public CardView[] cards = new CardView[Board.CardCount];
        public CursorView cursor;
        public SeatView[] seats = new SeatView[MemoryRules.MaxPlayers];
        public TurnLine turnLine;
        public ResultCardView resultCard;
        public TextMesh info;
        public TextMesh help;
        public MenuView menuView;
        public MenuButtonView menuButton;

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

        readonly List<InputAction> actions = new List<InputAction>();
        // Keys and clicks arrive from Input System callbacks; they are applied in order in Update.
        readonly Queue<Action> pendingCommands = new Queue<Action>();
        GameSession session;
        AppFlow app;
        BoardSnapshot previous;
        float resultTimer = -1f;
        Vector2 lastPointer;
        bool pointerSeen;
        bool menuButtonHover;

        void Awake()
        {
            app = new AppFlow(MatchSetup.Parse(PlayerPrefs.GetString(MatchSetupKey, "")));
            NewMatch();
            Publish();
        }

        /// <summary>A fresh match from the current setup (004 FR-T07): new session, table and seats reset.</summary>
        void NewMatch()
        {
            var setup = app.Setup;
            seedInUse = useFixedSeed ? seed : Environment.TickCount;
            session = new GameSession(setup.Players(), seedInUse, cpuLevel: setup.CpuLevel);
            configError = "";

            resultTimer = -1f;
            if (resultCard != null) resultCard.Hide();
            foreach (var seat in seats) if (seat != null) seat.ResetPile();
            LayoutSeats();
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null) cards[i].Snap(session.Game.States[i], session.Game.VisibleCard(i));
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
            Bind("<Keyboard>/enter", AppInput.Confirm);
            Bind("<Keyboard>/numpadEnter", AppInput.Confirm);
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
            if (menuButton != null && menuButton.Hit(world))
            {
                Apply(app.Handle(AppInput.Back, false), AppInput.Back);
                return;
            }
            int index = CardAt(screenPoint);
            if (index >= 0) session.HandleClick(index);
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
            if (mouse == null || camera == null) return;
            Vector2 screenPoint = mouse.position.ReadValue();
            Vector2 world = camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, -camera.transform.position.z));
            menuButtonHover = menuButton != null && menuButton.Hit(world);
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

        void Apply(AppAction action, AppInput input)
        {
            switch (action)
            {
                case AppAction.PassToGame: session.HandleInput(ToCommand(input)); break;
                case AppAction.StartMatch:
                    PlayerPrefs.SetString(MatchSetupKey, app.Setup.Serialize());
                    PlayerPrefs.Save();
                    NewMatch();
                    break;
                case AppAction.Restart: session.HandleInput(InputCommand.Restart); break;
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
            if (session == null)
            {
                if (info != null) info.text = "設定エラー：" + configError;
                return;
            }

            while (pendingCommands.Count > 0) pendingCommands.Dequeue()();

            // Spectating speed and pause act on the game's time (004 research R3).
            bool playing = app.Screen == AppScreen.Playing;
            Time.timeScale = playing ? app.Setup.EffectiveSpeed : app.Screen == AppScreen.Paused ? 0f : 1f;
            if (playing) session.Tick(Time.deltaTime);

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
            if (menuButton != null) menuButton.Show(playing && !ResultShown, menuButtonHover);
            if (resultCard != null && ResultShown) resultCard.SetSelection(app.Selection);
            bool watching = app.Setup.AllCpu && (playing || app.Screen == AppScreen.Paused);
            if (help != null) help.text = watching ? $"観戦中　×{app.Setup.EffectiveSpeed}　　·　　Esc　メニュー" : PlayHelp;

            Render();
            Publish();
        }

        BoardSnapshot Capture() => BoardSnapshot.From(session.Game, session.RestartCount);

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
            var rules = session.Game;
            switch (e.Kind)
            {
                case BoardEventKind.Restarted:
                    resultTimer = -1f;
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
                    int cardA = rules.VisibleCard(e.IndexA);
                    int cardB = rules.VisibleCard(e.IndexB);
                    cards[e.IndexA].FlyTo(seat.PileAnchor, 0.45f, () => seat.AddToPile(cardA));
                    cards[e.IndexB].FlyTo(seat.PileAnchor, 0.55f, () => seat.AddToPile(cardB));
                    break;
                }

                case BoardEventKind.Cleared:
                    resultTimer = 0f;
                    break;
            }
        }

        void ShowResult()
        {
            var rules = session.Game;
            var places = Ranking.Places(rules.Scores);
            var rows = new List<ResultCardView.Row>();
            foreach (int p in Ranking.Order(rules.Scores))
            {
                rows.Add(new ResultCardView.Row
                {
                    Place = places[p],
                    Name = $"{PlayerName(p)}　{KindName(p)}",
                    Score = rules.Scores[p],
                    Pairs = rules.Pairs[p],
                    Color = PlayerColor(p),
                });
            }
            string heading = rules.Winners.Count > 1
                ? "引き分け"
                : $"{PlayerName(rules.Winners[0])}（{KindName(rules.Winners[0])}）の勝ち";
            if (resultCard != null) resultCard.Show(heading, rows);
        }

        void LayoutSeats()
        {
            int count = session != null ? session.Game.Players.Count : 0;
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
            var rules = session.Game;
            for (int i = 0; i < cards.Length && i < Board.CardCount; i++)
            {
                if (cards[i] != null) cards[i].Render(rules.States[i], rules.VisibleCard(i));
            }

            if (cursor != null && cards[session.Cursor.Index] != null)
            {
                cursor.MoveTo(cards[session.Cursor.Index].transform.position);
                cursor.SetVisible(!rules.IsFinished);
            }

            for (int i = 0; i < seats.Length && i < rules.Players.Count; i++)
            {
                if (seats[i] == null) continue;
                bool isCurrent = i == rules.CurrentPlayer && !rules.IsFinished;
                seats[i].Set(PlayerColor(i), PlayerName(i), KindName(i), rules.Scores[i], rules.Misses[i],
                    isCurrent, isCurrent && rules.Players[i] == PlayerKind.Cpu);
            }

            if (turnLine != null && seats[rules.CurrentPlayer] != null)
            {
                turnLine.MoveTo(seats[rules.CurrentPlayer].transform.position + new Vector3(0f, -1.12f, 0f));
                turnLine.SetVisible(!rules.IsFinished);
            }

            if (info != null)
            {
                info.text = rules.IsFinished ? "" : $"残り　{Board.PairCount - rules.MatchedPairs}　組";
            }
        }

        void Publish()
        {
            if (session == null)
            {
                phase = "ConfigError";
                return;
            }

            var rules = session.Game;
            phase = rules.Phase.ToString();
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
            pairsText = string.Join(",", rules.Pairs);
            missesText = string.Join(",", rules.Misses);
            matchedPairs = rules.MatchedPairs;
            totalMisses = rules.TotalMisses;
            isCleared = rules.Phase == TurnPhase.Cleared;

            var winners = new List<int>();
            foreach (int w in rules.Winners) winners.Add(w + 1);
            winnersText = string.Join(",", winners);

            cursorIndex = session.Cursor.Index;
            restartCount = session.RestartCount;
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

        }

        string PlayerName(int index) => $"P{index + 1}";

        string KindName(int index) => session.Game.Players[index] == PlayerKind.Cpu ? "CPU" : "人間";

        static Color PlayerColor(int index) => Palette.Players[index % Palette.Players.Length];
    }
}
