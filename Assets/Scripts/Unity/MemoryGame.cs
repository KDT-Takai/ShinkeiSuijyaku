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

        [Header("Setup")]
        public PlayerKind[] playerKinds = { PlayerKind.Human, PlayerKind.Cpu };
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

        readonly List<InputAction> actions = new List<InputAction>();
        // Keys and clicks arrive from Input System callbacks; they are applied in order in Update.
        readonly Queue<Action<GameSession>> pendingCommands = new Queue<Action<GameSession>>();
        GameSession session;
        BoardSnapshot previous;
        float resultTimer = -1f;

        void Awake()
        {
            if (help != null) help.text = "矢印キー　移動　　·　　Space／クリック　めくる　　·　　R　やり直し";
            seedInUse = useFixedSeed ? seed : Environment.TickCount;
            try
            {
                session = new GameSession(playerKinds, seedInUse);
                configError = "";
            }
            catch (ArgumentException e)
            {
                session = null;
                configError = e.Message;
            }

            LayoutSeats();
            if (resultCard != null) resultCard.Hide();
            if (session != null) previous = Capture();
            Publish();
        }

        void OnEnable()
        {
            Bind("<Keyboard>/upArrow", InputCommand.Up);
            Bind("<Keyboard>/downArrow", InputCommand.Down);
            Bind("<Keyboard>/leftArrow", InputCommand.Left);
            Bind("<Keyboard>/rightArrow", InputCommand.Right);
            Bind("<Keyboard>/space", InputCommand.Flip);
            Bind("<Keyboard>/r", InputCommand.Restart);

            var click = new InputAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            click.AddBinding("<Touchscreen>/primaryTouch/press");
            click.performed += OnClick;
            click.Enable();
            actions.Add(click);
        }

        void OnClick(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Pointer pointer)) return;
            int index = CardAt(pointer.position.ReadValue());
            if (index >= 0) pendingCommands.Enqueue(s => s.HandleClick(index));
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

            while (pendingCommands.Count > 0) pendingCommands.Dequeue()(session);
            session.Tick(Time.deltaTime);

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

            Render();
            Publish();
        }

        BoardSnapshot Capture() => BoardSnapshot.From(session.Game, session.RestartCount);

        void Bind(string binding, InputCommand command)
        {
            var action = new InputAction(command.ToString(), InputActionType.Button, binding);
            action.performed += _ => pendingCommands.Enqueue(s => s.HandleInput(command));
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
            float spacing = count <= 2 ? 8.0f : count == 3 ? 5.2f : 4.0f;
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
                turnLine.MoveTo(seats[rules.CurrentPlayer].transform.position + new Vector3(0f, -0.88f, 0f));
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
        }

        string PlayerName(int index) => $"P{index + 1}";

        string KindName(int index) => session.Game.Players[index] == PlayerKind.Cpu ? "CPU" : "人間";

        static Color PlayerColor(int index) => Palette.Players[index % Palette.Players.Length];
    }
}
