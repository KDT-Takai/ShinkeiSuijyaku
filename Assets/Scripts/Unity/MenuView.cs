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

        public SpriteRenderer cover;
        public SpriteRenderer dim;
        public FramedPanel panel;
        // A gold hairline with a diamond in the middle, under the heading.
        public Transform ornament;
        public SpriteRenderer[] ornamentLines = new SpriteRenderer[2];
        public TextMesh title;
        public TextMesh subtitle;
        public TextMesh suits;
        public TextMesh heading;
        public TextMesh body;
        public RulesView rules;
        public TitleView choices;
        public SetupView setup;
        public RoundRect highlight;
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
            foreach (var r in new[] { dim, ornamentLines[0], ornamentLines[1] }) r.sprite = CardArt.Pixel;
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
            panel.gameObject.SetActive(paused || onRules);
            panel.transform.localPosition = new Vector3(0f, onRules ? 0f : 0.2f, 0f);
            if (onRules) panel.Layout(19.6f, 11.4f);
            else panel.Layout(6.4f, 6.4f);
            if (onRules) rules.Show(flow.RulesMode, flow.RulesFromTitle);
            else rules.Hide();
            if (flow.Screen == AppScreen.Title) choices.Show(flow.Selection);
            else choices.Hide();
            if (flow.Screen == AppScreen.Setup) setup.Show(flow);
            else setup.Hide();
            title.gameObject.SetActive(flow.Screen == AppScreen.Title);
            subtitle.gameObject.SetActive(flow.Screen == AppScreen.Title);
            suits.gameObject.SetActive(false);
            heading.gameObject.SetActive(flow.Screen != AppScreen.Title && !flow.RulesFromTitle);
            body.gameObject.SetActive(false);

            ornament.gameObject.SetActive(flow.Screen == AppScreen.Setup || paused);
            switch (flow.Screen)
            {
                case AppScreen.Title:
                    SetRows(new string[0], null, 0f, 0);
                    break;
                case AppScreen.Setup:
                    heading.text = ModeName(flow.Mode);
                    heading.transform.localPosition = new Vector3(0f, setup.HeadingY, 0f);
                    ornament.localPosition = new Vector3(0f, setup.HeadingY - 0.65f, 0f);
                    SetRows(new string[0], null, 0f, 0);
                    break;
                case AppScreen.Rules:
                    heading.text = "ルール　" + ModeName(flow.RulesMode);
                    heading.transform.localPosition = new Vector3(0f, 5.05f, 0f);
                    SetRows(BackItem, null, -4.75f, 0);
                    break;
                case AppScreen.Paused:
                    heading.text = "一時停止";
                    heading.transform.localPosition = new Vector3(0f, 2.45f, 0f);
                    ornament.localPosition = new Vector3(0f, 1.8f, 0f);
                    SetRows(PauseItems, null, 0.9f, flow.Selection);
                    break;
            }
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
                labels[i].color = selected ? (isValue ? (Color)CardArt.Gold : CardArt.Ink) : CardArt.TextSoft;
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
                // The chosen row is an ivory chip, like a card turned face up.
                highlight.Place(0f, RowY(Mathf.Clamp(selection, 0, names.Length - 1)), twoColumns ? 8.4f : 4.4f, RowStep - 0.12f);
            }
        }

        float RowY(int i) => rowTop - i * RowStep;

        /// <summary>Row under a world point, or -1.</summary>
        public int RowAt(Vector2 world)
        {
            if (!gameObject.activeSelf) return -1;
            if (choices.gameObject.activeSelf) return choices.ItemAt(world);
            if (setup.gameObject.activeSelf) return setup.RowAt(world);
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
        /// <summary>On the setup screen: the row under a world point and which of its choices (-1 for none).</summary>
        public int SetupHitAt(Vector2 world, out int option)
        {
            option = -1;
            return setup.gameObject.activeInHierarchy ? setup.HitAt(world, out option) : -1;
        }

        /// <summary>The rules tab under a world point, or null.</summary>
        public GameMode? RulesTabAt(Vector2 world) => rules.TabAt(world);

        static string ModeName(GameMode mode) =>
            mode == GameMode.Poker ? "ポーカー衰弱" : mode == GameMode.Thirteen ? "13衰弱" : "クラシック";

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
            view.panel = FramedPanel.Create("Panel", go.transform, Order + 1, "♠");
            view.panel.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            view.panel.Layout(6.4f, 6.4f);
            view.panel.gameObject.SetActive(false);

            view.ornament = new GameObject("Ornament").transform;
            view.ornament.SetParent(go.transform, false);
            for (int i = 0; i < 2; i++)
            {
                view.ornamentLines[i] = UiText.Sprite($"Line{i}", view.ornament, null, Deco.GoldDim, Order + 3);
                view.ornamentLines[i].transform.localPosition = new Vector3(i == 0 ? -1.05f : 1.05f, 0f, 0f);
                view.ornamentLines[i].transform.localScale = new Vector3(1.6f, 0.025f, 1f);
            }
            UiText.Create("Diamond", view.ornament, "♦", 40, TextAnchor.MiddleCenter, Order + 3, CardArt.Gold);

            view.title = UiText.Create("Title", go.transform, "神経衰弱", 200, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.title.transform.localPosition = new Vector3(0f, 4.15f, 0f);
            view.subtitle = UiText.Create("Subtitle", go.transform, "MEMORY  MATCH", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.Gold, FontRole.Serif);
            view.subtitle.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            view.suits = UiText.Create("Suits", go.transform,
                "♠　<color=#A92A24>♥</color>　<color=#A92A24>♦</color>　♣", 72, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft);
            view.suits.richText = true;
            view.suits.transform.localPosition = new Vector3(0f, 0.75f, 0f);

            view.heading = UiText.Create("Heading", go.transform, "", 80, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.body = UiText.Create("Body", go.transform, "", 38, TextAnchor.UpperCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            view.body.richText = true;

            view.rules = RulesView.Create(go.transform);
            view.choices = TitleView.Create(go.transform);
            view.setup = SetupView.Create(go.transform);
            view.body.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            view.body.lineSpacing = 1.2f;

            view.highlight = RoundRect.Create("Highlight", go.transform, CardArt.Ivory, Order + 2, false);
            for (int i = 0; i < MaxRows; i++)
            {
                view.labels[i] = UiText.Create($"Row{i}", go.transform, "", 58, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
                view.labels[i].richText = true;
                view.values[i] = UiText.Create($"Value{i}", go.transform, "", 56, TextAnchor.MiddleCenter, Order + 3, CardArt.TextSoft, FontRole.Mincho);
            }
            go.SetActive(false);
            return view;
        }
    }
}
