using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The screens around the match (004 FR-T01, FR-T13): title, match setup, how to play and the pause menu.
    /// A full-screen felt cover (or a dimmed table for the pause menu) with a heading and selectable rows.
    /// Draws what AppFlow says and answers which row a world point hits.
    /// </summary>
    public sealed class MenuView : MonoBehaviour
    {
        public const int MaxRows = 9;
        const int Order = 120;
        const float RowStep = 0.82f;

        static readonly string[] TitleItems = { "クラシック", "ポーカー衰弱", "あそびかた" };
        static readonly string[] PauseItems = { "つづける", "ルール", "やり直す", "タイトルへ" };
        static readonly string[] BackItem = { "もどる" };
        static readonly string[] LevelNames = { "弱い", "普通", "強い" };

        const string HowToText =
            "<color=#C8A45D>クラシック</color>\n" +
            "52枚のトランプを裏向きに並べ、1回に2枚めくります。\n" +
            "同じ数字ならペアで +100 点、続けてめくれます。違う数字ならミスで -10 点、次の人の番。\n" +
            "全部そろったら終わり。点数がいちばん高い人の勝ちです。\n\n" +
            "<color=#C8A45D>ポーカー衰弱</color>\n" +
            "1枚ずつ5枚までめくれます。めくったカード全部で役ができていれば「勝負」で取れて、続けてめくれます。\n" +
            "役がないのに勝負するか、5枚めくって役がなければバースト。カードは裏に戻ります。\n" +
            "ペア 100　スリーカード 300　ツーペア 250　フォーカード 1200\n" +
            "ストレート 500　フラッシュ 600　フルハウス 800　ストレートフラッシュ 3000\n" +
            "人数を1人にすると、バースト10回までで自己ベストをめざすひとりモードです。\n\n" +
            "矢印キー 移動　Space／クリック めくる　Enter 勝負　R やり直し　Esc メニュー";

        // 007 ルール表示（FR-E06）。ポーカー衰弱は役の一覧を3列で出す。
        const string ClassicRules =
            "52枚のトランプを裏向きに並べ、1回の手番で2枚めくります。\n" +
            "同じ数字（マークは問わない）ならペア成立で +100 点。カードを取って、同じ人がもう一度めくれます。\n" +
            "違う数字ならミスで -10 点（0 点より下にはなりません）。カードは裏に戻り、次の人の番です。\n" +
            "26組すべてそろったら終わり。点数がいちばん高い人の勝ちです。";

        const string PokerRulesText =
            "1枚ずつ、1回の手番で5枚までめくれます。2枚目からは「勝負」か「もう1枚」を選びます。\n" +
            "勝負のとき、めくったカード全部でちょうどその枚数の役ができていれば全部取れて、続けてめくれます。\n" +
            "役がないのに勝負するか、5枚めくって役がなければバースト。カードは裏に戻り、次の人の番です。\n" +
            "ひとりで遊ぶときはバースト10回まで。カードがなくなるか、残りで役が作れなくなったら終わりです。";

        static readonly string[] HandNames =
            { "ペア", "スリーカード", "ツーペア", "フォーカード", "ストレート", "フラッシュ", "フルハウス", "ストレートフラッシュ" };
        static readonly string[] HandShapes =
        {
            "2枚　同じ数字", "3枚　同じ数字", "4枚　同じ数字2枚が2組", "4枚　同じ数字",
            "5枚　数字が5つ連続（A は 1 にも 14 にも）", "5枚　同じマーク", "5枚　同じ数字3枚＋2枚", "5枚　同じマークで5つ連続",
        };
        static readonly PokerHand[] HandOrder =
        {
            PokerHand.OnePair, PokerHand.ThreeOfAKind, PokerHand.TwoPair, PokerHand.FourOfAKind,
            PokerHand.Straight, PokerHand.Flush, PokerHand.FullHouse, PokerHand.StraightFlush,
        };

        public SpriteRenderer cover;
        public SpriteRenderer dim;
        public SpriteRenderer panel;
        public SpriteRenderer panelEdge;
        public TextMesh title;
        public TextMesh subtitle;
        public TextMesh suits;
        public TextMesh heading;
        public TextMesh body;
        public TextMesh tableNames;
        public TextMesh tableShapes;
        public TextMesh tablePoints;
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
            bool rules = flow.Screen == AppScreen.Rules;
            // Over the table (pause, rules) the board shows dimmed behind a panel; elsewhere the felt cover.
            cover.enabled = !paused && !rules;
            dim.enabled = paused || rules;
            panel.enabled = panelEdge.enabled = paused || rules;
            panel.transform.localPosition = new Vector3(0f, rules ? 0f : 0.2f, 0f);
            panel.transform.localScale = rules ? new Vector3(13.6f, 11.0f, 1f) : new Vector3(6.4f, 6.4f, 1f);
            panelEdge.transform.localPosition = new Vector3(0f, rules ? 5.5f : 3.4f, 0f);
            panelEdge.transform.localScale = new Vector3(rules ? 13.6f : 6.4f, 0.03f, 1f);
            bool table = rules && flow.Mode == GameMode.Poker;
            tableNames.gameObject.SetActive(table);
            tableShapes.gameObject.SetActive(table);
            tablePoints.gameObject.SetActive(table);
            title.gameObject.SetActive(flow.Screen == AppScreen.Title);
            subtitle.gameObject.SetActive(flow.Screen == AppScreen.Title);
            suits.gameObject.SetActive(flow.Screen == AppScreen.Title);
            heading.gameObject.SetActive(flow.Screen != AppScreen.Title);
            body.gameObject.SetActive(flow.Screen == AppScreen.HowTo || rules);

            switch (flow.Screen)
            {
                case AppScreen.Title:
                    SetRows(TitleItems, null, -0.9f, flow.Selection);
                    break;
                case AppScreen.Setup:
                    heading.text = flow.Mode == GameMode.Poker ? "ポーカー衰弱" : "クラシック";
                    heading.transform.localPosition = new Vector3(0f, 4.6f, 0f);
                    ShowSetup(flow);
                    break;
                case AppScreen.HowTo:
                    heading.text = "あそびかた";
                    heading.transform.localPosition = new Vector3(0f, 4.6f, 0f);
                    body.transform.localPosition = new Vector3(0f, 3.5f, 0f);
                    body.text = HowToText;
                    SetRows(BackItem, null, -4.3f, 0);
                    break;
                case AppScreen.Rules:
                    heading.text = flow.Mode == GameMode.Poker ? "ルール　ポーカー衰弱" : "ルール　クラシック";
                    heading.transform.localPosition = new Vector3(0f, 4.55f, 0f);
                    body.transform.localPosition = new Vector3(0f, 3.6f, 0f);
                    body.text = table ? PokerRulesText : ClassicRules;
                    if (table) ShowHandTable();
                    SetRows(BackItem, null, -4.5f, 0);
                    break;
                case AppScreen.Paused:
                    heading.text = "一時停止";
                    heading.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                    SetRows(PauseItems, null, 0.9f, flow.Selection);
                    break;
            }
        }

        void ShowHandTable()
        {
            var points = new string[HandOrder.Length];
            for (int i = 0; i < HandOrder.Length; i++) points[i] = $"{PokerHands.Points(HandOrder[i])} 点";
            tableNames.text = string.Join("\n", HandNames);
            tableShapes.text = string.Join("\n", HandShapes);
            tablePoints.text = string.Join("\n", points);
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
            view.title.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            view.subtitle = UiText.Create("Subtitle", go.transform, "MEMORY  MATCH", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.Gold, FontRole.Serif);
            view.subtitle.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            view.suits = UiText.Create("Suits", go.transform,
                "♠　<color=#A92A24>♥</color>　<color=#A92A24>♦</color>　♣", 72, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft);
            view.suits.richText = true;
            view.suits.transform.localPosition = new Vector3(0f, 0.75f, 0f);

            view.heading = UiText.Create("Heading", go.transform, "", 80, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.body = UiText.Create("Body", go.transform, "", 38, TextAnchor.UpperCenter, Order + 3, CardArt.TextSoft);
            view.body.richText = true;

            float tableTop = 1.4f;
            view.tableNames = UiText.Create("HandNames", go.transform, "", 44, TextAnchor.UpperLeft, Order + 3, CardArt.Gold);
            view.tableNames.transform.localPosition = new Vector3(-5.9f, tableTop, 0f);
            view.tableShapes = UiText.Create("HandShapes", go.transform, "", 44, TextAnchor.UpperLeft, Order + 3, CardArt.TextSoft);
            view.tableShapes.transform.localPosition = new Vector3(-1.6f, tableTop, 0f);
            view.tablePoints = UiText.Create("HandPoints", go.transform, "", 44, TextAnchor.UpperRight, Order + 3, CardArt.TextSoft);
            view.tablePoints.transform.localPosition = new Vector3(5.9f, tableTop, 0f);
            foreach (var t in new[] { view.tableNames, view.tableShapes, view.tablePoints })
            {
                t.lineSpacing = 1.35f;
                t.gameObject.SetActive(false);
            }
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
