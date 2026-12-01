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
        /// <summary>Where the chosen custom mode and expectation display are kept between launches (003 FR-H17).</summary>
        public const string CustomKey = "MemoryMatch.Custom";
        public const string ShowExpectationKey = "MemoryMatch.ShowExpectation";
        /// <summary>The last match setup (004 FR-T06).</summary>
        public const string MatchSetupKey = "MemoryMatch.MatchSetup";

        const string PlayHelp = "矢印キー　移動　　·　　Space／クリック　めくる　　·　　R　やり直し　　·　　Tab　設定　　·　　Esc　メニュー";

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
        public SakibareView sakibareView;
        public SettingsPanelView settingsPanel;
        public HoryuView horyuView;
        public MenuView menuView;
        public AudioSource audioSource;

        [Header("先バレの効果音（空なら無音）")]
        public AudioClip puchunSound;
        public AudioClip pokyunSound;

        [Header("保留の効果音（空なら無音）")]
        public AudioClip horyuAppearSound;
        public AudioClip horyuRiseSound;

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
        public int sakibareRate;
        public bool settingsOpen;
        public int settingsSelection;
        public bool sakibareActive;
        public string lastSakibare = "";
        public int sakibareCount;
        public string customMode = "";
        public bool showExpectation;
        public bool horyuActive;
        public string horyuColor = "";
        public string lastHoryu = "";
        public int horyuCount;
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
        SettingsMenu sharedSettings;
        BoardSnapshot previous;
        float resultTimer = -1f;
        int shownSakibareCount;
        int glowingCard = -1;
        CustomMode savedMode;
        bool savedShowExpectation;
        int shownHoryuCount;
        bool wasHoryuActive;
        int horyuRestartCount;
        HoryuColor shownHoryuColor;
        float horyuSinceStart;
        float horyuSinceRise;

        void Awake()
        {
            savedMode = CustomModes.Normalize(PlayerPrefs.GetInt(CustomKey, (int)CustomModes.Default));
            savedShowExpectation = PlayerPrefs.GetInt(ShowExpectationKey, 0) == 1;
            sharedSettings = new SettingsMenu(savedMode, savedShowExpectation);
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
            session.UseSettings(sharedSettings);
            configError = "";

            resultTimer = -1f;
            if (resultCard != null) resultCard.Hide();
            if (sakibareView != null) sakibareView.Hide();
            if (horyuView != null) horyuView.Hide();
            if (glowingCard >= 0 && cards[glowingCard] != null) cards[glowingCard].HidePokyun();
            glowingCard = -1;
            shownSakibareCount = shownHoryuCount = 0;
            wasHoryuActive = false;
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
            Bind("<Keyboard>/tab", AppInput.Settings);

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

        bool SettingsAvailable => app.Screen == AppScreen.Title || app.Screen == AppScreen.Playing;
        bool ResultShown => resultCard != null && resultCard.Visible;

        void HandleClickAt(Vector2 screenPoint, Vector2 world)
        {
            if (settingsPanel != null && SettingsAvailable)
            {
                if (settingsPanel.HitTab(world))
                {
                    ToggleSettings();
                    return;
                }
                int option = settingsPanel.OptionAt(world);
                if (option >= 0)
                {
                    if (app.Screen == AppScreen.Playing) session.HandleSettingsClick(option);
                    else sharedSettings.SelectAt(option);
                    return;
                }
                if (settingsPanel.Covers(world)) return;
            }
            if (app.Screen != AppScreen.Playing)
            {
                int row = menuView != null ? menuView.RowAt(world) : -1;
                if (row >= 0) Apply(app.Click(row, false), AppInput.Confirm);
                return;
            }
            if (ResultShown)
            {
                int option = resultCard.OptionAt(world);
                if (option >= 0) Apply(app.Click(option, true), AppInput.Confirm);
                return;
            }
            int index = CardAt(screenPoint);
            if (index >= 0) session.HandleClick(index);
        }

        void ToggleSettings()
        {
            if (app.Screen == AppScreen.Playing) session.HandleInput(InputCommand.ToggleSettings);
            else sharedSettings.Toggle();
        }

        /// <summary>Keys go to the open settings screen first, then to the screen flow (004 research R1).</summary>
        void HandleKey(AppInput input)
        {
            if (sharedSettings.IsOpen && SettingsAvailable)
            {
                if (app.Screen == AppScreen.Playing)
                {
                    session.HandleInput(input == AppInput.Back ? InputCommand.ToggleSettings : ToCommand(input));
                    return;
                }
                switch (input)
                {
                    case AppInput.Up: sharedSettings.Move(-1); break;
                    case AppInput.Down: sharedSettings.Move(1); break;
                    case AppInput.Confirm: sharedSettings.Confirm(); break;
                    case AppInput.Settings: case AppInput.Back: sharedSettings.Toggle(); break;
                }
                return;
            }
            Apply(app.Handle(input, ResultShown), input);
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
                case AppAction.OpenSettings: sharedSettings.Toggle(); break;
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
                case AppInput.Settings: return InputCommand.ToggleSettings;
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

            if (menuView != null) menuView.Show(app, sharedSettings.Mode);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(SettingsAvailable);
            if (resultCard != null && ResultShown) resultCard.SetSelection(app.Selection);
            bool watching = app.Setup.AllCpu && (playing || app.Screen == AppScreen.Paused);
            if (help != null) help.text = watching ? $"観戦中　×{app.Setup.EffectiveSpeed}　　·　　Esc　メニュー" : PlayHelp;

            Render();
            RenderSakibare();
            RenderHoryu();
            RenderSettings();
            Publish();
        }

        /// <summary>Draws the settings screen and saves the choices when they change (002 FR-S09, 003 FR-H15〜FR-H17).</summary>
        void RenderSettings()
        {
            var menu = session.Settings;
            if (settingsPanel != null) settingsPanel.Set(menu.IsOpen, menu.Selection, menu.Mode, menu.ShowExpectation);
            if (menu.Mode != savedMode || menu.ShowExpectation != savedShowExpectation)
            {
                savedMode = menu.Mode;
                savedShowExpectation = menu.ShowExpectation;
                PlayerPrefs.SetInt(CustomKey, (int)savedMode);
                PlayerPrefs.SetInt(ShowExpectationKey, savedShowExpectation ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Draws the hold above the board (003 FR-H11〜FR-H14): hides 「残り N 組」 while it shows, pops on each
        /// colour step, and plays the optional sounds. The final colour is never shown or logged before it is reached.
        /// </summary>
        void RenderHoryu()
        {
            bool active = session.IsHoryuActive;
            if (session.HoryuCount != shownHoryuCount)
            {
                shownHoryuCount = session.HoryuCount;
                horyuRestartCount = session.RestartCount;
                shownHoryuColor = HoryuColor.White;
                horyuSinceStart = horyuSinceRise = 0f;
                lastEffect = $"Horyu {session.PendingIndex} {PlayerName(session.Game.CurrentPlayer)}";
                effectCount++;
                Play(horyuAppearSound);
            }

            if (active)
            {
                var color = session.HoryuColor;
                if (color != shownHoryuColor)
                {
                    shownHoryuColor = color;
                    horyuSinceRise = 0f;
                    Play(horyuRiseSound);
                }
                horyuSinceStart += Time.deltaTime;
                horyuSinceRise += Time.deltaTime;
                if (horyuView != null) horyuView.Show(color, horyuSinceStart, horyuSinceRise, session.Settings.ShowExpectation);
                if (info != null) info.gameObject.SetActive(false);
            }
            else
            {
                if (wasHoryuActive && session.HasLastHoryu && session.RestartCount == horyuRestartCount)
                {
                    lastEffect = $"HoryuEnd {session.LastHoryuColor} {session.LastHoryuCard} {PlayerName(session.LastHoryuPlayer)}";
                    effectCount++;
                }
                if (horyuView != null) horyuView.Hide();
                if (info != null) info.gameObject.SetActive(true);
            }
            wasHoryuActive = active;
        }

        void Play(AudioClip clip)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
        }

        /// <summary>Draws the running pre-notice (002 FR-S02) and starts its sound once (FR-S15).</summary>
        void RenderSakibare()
        {
            if (session.SakibareCount != shownSakibareCount)
            {
                shownSakibareCount = session.SakibareCount;
                lastEffect = $"Sakibare {session.LastSakibareKind} {session.LastSakibareCard} {PlayerName(session.LastSakibarePlayer)}";
                effectCount++;
                var clip = session.LastSakibareKind == SakibareKind.Puchun ? puchunSound : pokyunSound;
                if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
            }

            bool puchun = session.IsSakibareActive && session.PendingKind == SakibareKind.Puchun;
            bool pokyun = session.IsSakibareActive && session.PendingKind == SakibareKind.Pokyun;

            if (sakibareView != null)
            {
                if (puchun) sakibareView.ShowPuchun(session.PendingElapsed);
                else sakibareView.Hide();
            }

            int target = pokyun ? session.PendingIndex : -1;
            if (glowingCard >= 0 && glowingCard != target && cards[glowingCard] != null) cards[glowingCard].HidePokyun();
            glowingCard = target;
            if (target >= 0 && cards[target] != null) cards[target].ShowPokyun(session.PendingElapsed);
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

            // 002 contracts/sakibare-state.md. Whether the held card will match is never published (FR-S08).
            sakibareRate = session.SakibareRate;
            settingsOpen = session.Settings.IsOpen;
            settingsSelection = session.Settings.Selection;
            customMode = session.Settings.Mode.ToString();
            showExpectation = session.Settings.ShowExpectation;
            // 003 contracts/horyu-state.md: only the colour shown now; the final colour once the hold has ended.
            horyuActive = session.IsHoryuActive;
            horyuColor = horyuActive ? session.HoryuColor.ToString() : "";
            horyuCount = session.HoryuCount;
            lastHoryu = session.HasLastHoryu
                ? $"{session.LastHoryuColor} {session.LastHoryuCard} {PlayerName(session.LastHoryuPlayer)}"
                : "";
            sakibareActive = session.IsSakibareActive;
            sakibareCount = session.SakibareCount;
            lastSakibare = session.SakibareCount == 0
                ? ""
                : $"{session.LastSakibareKind} {session.LastSakibareCard} {PlayerName(session.LastSakibarePlayer)}";
        }

        string PlayerName(int index) => $"P{index + 1}";

        string KindName(int index) => session.Game.Players[index] == PlayerKind.Cpu ? "CPU" : "人間";

        static Color PlayerColor(int index) => Palette.Players[index % Palette.Players.Length];
    }
}
