using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The screens around the match (004 FR-T01, FR-T13): title, match setup, rules and the pause menu.
    /// A full-screen felt cover (or a dimmed table for the pause menu) with a heading and selectable rows.
    /// Draws what AppFlow says and answers which row a world point hits.
    /// </summary>
    public sealed class MenuView : MonoBehaviour
    {
        public const int MaxRows = 9;
        const int Order = 120;
        const float RowStep = 0.82f;

        static readonly string[] PauseItems = { "つづける", "ルール", "やり直す", "タイトルへ" };
        static readonly string[] BackItem = { "もどる" };
        static readonly string[] LevelNames = { "弱い", "普通", "強い" };

        public SpriteRenderer cover;
        public SpriteRenderer dim;
        public SpriteRenderer panel;
        public SpriteRenderer panelEdge;
        public TextMesh title;
        public TextMesh subtitle;
        public TextMesh suits;
        public TextMesh heading;
        public TextMesh body;
        public RulesView rules;
        public TitleView choices;
        public SpriteRenderer highlight;
        public TextMesh[] labels = new TextMesh[MaxRows];
        public TextMesh[] values = new TextMesh[MaxRows];

        /// <summary>X of the centre of the value column ("‹ value ›"); its left half steps back.</summary>
        const float ValueX = 2.4f;

        float rowTop;
        int rowCount;
        readonly bool[] rowHasValue = new bool[MaxRows];

        void Awake()
        {
            cover.sprite = CardArt.Felt;
            foreach (var r in new[] { dim, panel, panelEdge, highlight }) r.sprite = CardArt.Pixel;
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Draws the screen AppFlow is on. Hidden while playing.</summary>
        public void Show(AppFlow flow)
        {
            if (flow.Screen == AppScreen.Playing)
            {
                Hide();
                return;
            }
            gameObject.SetActive(true);
            FitToCamera();

            bool paused = flow.Screen == AppScreen.Paused;
            bool onRules = flow.Screen == AppScreen.Rules;
            // Over the table (pause, rules in a match) the board shows dimmed behind a panel; elsewhere the felt cover.
            bool overTable = paused || (onRules && !flow.RulesFromTitle);
            cover.enabled = !overTable;
            dim.enabled = overTable;
            panel.enabled = panelEdge.enabled = paused || onRules;
            panel.transform.localPosition = new Vector3(0f, onRules ? 0f : 0.2f, 0f);
            panel.transform.localScale = onRules ? new Vector3(19.6f, 11.4f, 1f) : new Vector3(6.4f, 6.4f, 1f);
            panelEdge.transform.localPosition = new Vector3(0f, onRules ? 5.7f : 3.4f, 0f);
            panelEdge.transform.localScale = new Vector3(onRules ? 19.6f : 6.4f, 0.03f, 1f);
            if (onRules) rules.Show(flow.RulesMode, flow.RulesFromTitle);
            else rules.Hide();
            if (flow.Screen == AppScreen.Title) choices.Show(flow.Selection);
            else choices.Hide();
            title.gameObject.SetActive(flow.Screen == AppScreen.Title);
            subtitle.gameObject.SetActive(flow.Screen == AppScreen.Title);
            suits.gameObject.SetActive(false);
            heading.gameObject.SetActive(flow.Screen != AppScreen.Title && !flow.RulesFromTitle);
            body.gameObject.SetActive(false);

            switch (flow.Screen)
            {
                case AppScreen.Title:
                    SetRows(new string[0], null, 0f, 0);
                    break;
                case AppScreen.Setup:
                    heading.text = flow.Mode == GameMode.Poker ? "ポーカー衰弱" : "クラシック";
                    heading.transform.localPosition = new Vector3(0f, 4.6f, 0f);
                    ShowSetup(flow);
                    break;
                case AppScreen.Rules:
                    heading.text = flow.RulesMode == GameMode.Poker ? "ルール　ポーカー衰弱" : "ルール　クラシック";
                    heading.transform.localPosition = new Vector3(0f, 5.05f, 0f);
                    SetRows(BackItem, null, -4.75f, 0);
                    break;
                case AppScreen.Paused:
                    heading.text = "一時停止";
                    heading.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                    SetRows(PauseItems, null, 0.9f, flow.Selection);
                    break;
            }
        }

        void ShowSetup(AppFlow flow)
        {
            var rows = flow.SetupRows;
            var setup = flow.Setup;
            var names = new string[rows.Count];
            var vals = new string[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                switch (rows[i])
                {
                    case SetupRow.Count: names[i] = "人数"; vals[i] = $"‹　{setup.PlayerCount}人　›"; break;
                    case SetupRow.Seat1: case SetupRow.Seat2: case SetupRow.Seat3: case SetupRow.Seat4:
                        int seat = rows[i] - SetupRow.Seat1;
                        names[i] = $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Players[seat])}>■</color>　P{seat + 1}";
                        vals[i] = setup.Seat(seat) == PlayerKind.Human ? "‹　人間　›" : "‹　CPU　›";
                        break;
                    case SetupRow.Level: names[i] = "CPU の強さ"; vals[i] = $"‹　{LevelNames[(int)setup.CpuLevel]}　›"; break;
                    case SetupRow.Speed: names[i] = "観戦の速さ"; vals[i] = $"‹　×{setup.SpectateSpeed}　›"; break;
                    case SetupRow.Start:
                        names[i] = setup.Solo ? "ひとりではじめる" : setup.AllCpu ? "観戦をはじめる" : "対戦をはじめる";
                        vals[i] = null;
                        break;
                    case SetupRow.Back: names[i] = "もどる"; vals[i] = null; break;
                }
            }
            SetRows(names, vals, 3.4f, flow.Selection);
        }

        void SetRows(string[] names, string[] vals, float top, int selection)
        {
            rowTop = top;
            rowCount = names.Length;
            bool twoColumns = vals != null;
            for (int i = 0; i < MaxRows; i++)
            {
                bool used = i < names.Length;
                rowHasValue[i] = used && twoColumns && vals[i] != null;
                labels[i].gameObject.SetActive(used);
                values[i].gameObject.SetActive(used && twoColumns && vals[i] != null);
                if (!used) continue;
                float y = RowY(i);
                bool selected = i == selection;
                bool isValue = twoColumns && vals[i] != null;
                labels[i].text = names[i];
                labels[i].anchor = isValue ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                labels[i].transform.localPosition = new Vector3(isValue ? -3.2f : 0f, y, 0f);
                labels[i].color = selected ? (Color)CardArt.Gold : CardArt.TextSoft;
                if (isValue)
                {
                    values[i].text = vals[i];
                    values[i].transform.localPosition = new Vector3(ValueX, y, 0f);
                    values[i].color = selected ? (Color)CardArt.Gold : CardArt.TextSoft;
                }
            }
            highlight.gameObject.SetActive(names.Length > 0);
            if (names.Length > 0)
            {
                highlight.transform.localPosition = new Vector3(0f, RowY(Mathf.Clamp(selection, 0, names.Length - 1)), 0f);
                highlight.transform.localScale = new Vector3(twoColumns ? 8.4f : 5.0f, RowStep - 0.1f, 1f);
            }
        }

        float RowY(int i) => rowTop - i * RowStep;

        /// <summary>Row under a world point, or -1.</summary>
        public int RowAt(Vector2 world)
        {
            if (!gameObject.activeSelf) return -1;
            if (choices.gameObject.activeSelf) return choices.ItemAt(world);
            var local = world - (Vector2)transform.position;
            if (Mathf.Abs(local.x) > 4.4f) return -1;
            for (int i = 0; i < rowCount; i++)
            {
                if (Mathf.Abs(local.y - RowY(i)) <= RowStep / 2f) return i;
            }
            return -1;
        }

        /// <summary>
        /// Which way a click at a world point changes a value row: -1 on the left half of the value ("‹"),
        /// otherwise +1 (the right half "›", or the row's label).
        /// </summary>
        /// <summary>The rules tab under a world point, or null.</summary>
        public GameMode? RulesTabAt(Vector2 world) => rules.TabAt(world);

        public int StepAt(Vector2 world)
        {
            int row = RowAt(world);
            if (row < 0 || !rowHasValue[row]) return 1;
            float x = world.x - transform.position.x;
            return x > ValueX - 1.5f && x < ValueX ? -1 : 1;
        }

        void FitToCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, -4f);
            float h = cam.orthographicSize * 2f * 1.06f;
            float w = Mathf.Max(h * cam.aspect, h * 16f / 9f) * 1.06f;
            var size = cover.sprite.bounds.size;
            cover.transform.localScale = new Vector3(w / size.x, h / size.y, 1f);
            dim.transform.localScale = new Vector3(w, h, 1f);
        }

        public static MenuView Create()
        {
            var go = new GameObject("Menus");
            var view = go.AddComponent<MenuView>();
            view.cover = UiText.Sprite("Cover", go.transform, null, Color.white, Order);
            view.dim = UiText.Sprite("Dim", go.transform, null, new Color(0f, 0f, 0f, 0.6f), Order);
            var felt = new Color(0.07f, 0.17f, 0.13f, 0.97f);
            view.panel = UiText.Sprite("Panel", go.transform, null, felt, Order + 1);
            view.panel.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            view.panel.transform.localScale = new Vector3(6.4f, 6.4f, 1f);
            view.panelEdge = UiText.Sprite("PanelEdge", go.transform, null, CardArt.Gold, Order + 1);
            view.panelEdge.transform.localPosition = new Vector3(0f, 3.4f, 0f);
            view.panelEdge.transform.localScale = new Vector3(6.4f, 0.03f, 1f);

            view.title = UiText.Create("Title", go.transform, "神経衰弱", 200, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.title.transform.localPosition = new Vector3(0f, 4.15f, 0f);
            view.subtitle = UiText.Create("Subtitle", go.transform, "MEMORY  MATCH", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.Gold, FontRole.Serif);
            view.subtitle.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            view.suits = UiText.Create("Suits", go.transform,
                "♠　<color=#A92A24>♥</color>　<color=#A92A24>♦</color>　♣", 72, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft);
            view.suits.richText = true;
            view.suits.transform.localPosition = new Vector3(0f, 0.75f, 0f);

            view.heading = UiText.Create("Heading", go.transform, "", 80, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.body = UiText.Create("Body", go.transform, "", 38, TextAnchor.UpperCenter, Order + 3, CardArt.TextSoft);
            view.body.richText = true;

            view.rules = RulesView.Create(go.transform);
            view.choices = TitleView.Create(go.transform);
            view.body.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            view.body.lineSpacing = 1.2f;

            view.highlight = UiText.Sprite("Highlight", go.transform, null, new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.16f), Order + 2);
            for (int i = 0; i < MaxRows; i++)
            {
                view.labels[i] = UiText.Create($"Row{i}", go.transform, "", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft);
                view.labels[i].richText = true;
                view.values[i] = UiText.Create($"Value{i}", go.transform, "", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft);
            }
            go.SetActive(false);
            return view;
        }
    }
}
