using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The match setup screen: one panel in the title's style. Each setting is a row of segmented choices
    /// (人数 1人〜4人, each seat 人間／CPU, CPU の強さ, 観戦の速さ); the current choice is filled gold. Below them a
    /// framed start button and もどる. Holds no rules: it draws AppFlow and says what a world point hits.
    /// </summary>
    public sealed class SetupView : MonoBehaviour
    {
        const int Order = 121;
        const int MaxRows = 9;
        const int MaxOptions = 4;
        const float PanelWidth = 12.4f;
        const float RowStep = 0.92f;
        const float RowHeight = 0.74f;
        const float LabelX = -5.5f;
        const float OptionsLeft = -1.2f;
        const float OptionsRight = 5.6f;
        const float OptionGap = 0.12f;
        const float StartWidth = 6.4f;
        const float StartHeight = 0.86f;

        static readonly string[] LevelNames = { "弱い", "普通", "強い" };
        static readonly Color PanelColor = new Color(0.05f, 0.13f, 0.10f, 0.92f);
        static readonly Color FrameColor = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.25f);
        static readonly Color OptionIdle = new Color(1f, 1f, 1f, 0.06f);
        static readonly Color RowFocus = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.08f);
        static readonly Color Ink = new Color(0.08f, 0.1f, 0.09f, 1f);
        static readonly Color SoftDim = new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.7f);

        public SpriteRenderer frame;
        public SpriteRenderer panel;
        public SpriteRenderer focus;
        public SpriteRenderer marker;
        public TextMesh[] labels = new TextMesh[MaxRows];
        public SpriteRenderer[] chips = new SpriteRenderer[MaxRows];
        public SpriteRenderer[] options = new SpriteRenderer[MaxRows * MaxOptions];
        public TextMesh[] optionTexts = new TextMesh[MaxRows * MaxOptions];
        public SpriteRenderer startFrame;
        public SpriteRenderer startFill;
        public TextMesh startText;
        public TextMesh backText;
        public SpriteRenderer backLine;

        // Layout of what is on screen, for hit tests.
        float top;
        int rowCount;
        int startRow = -1;
        int backRow = -1;
        readonly int[] optionCounts = new int[MaxRows];

        void Awake()
        {
            foreach (var r in new[] { frame, panel, focus, marker, startFrame, startFill, backLine }) r.sprite = CardArt.Pixel;
            foreach (var r in chips) r.sprite = CardArt.Pixel;
            foreach (var r in options) r.sprite = CardArt.Pixel;
        }

        /// <summary>Where the screen heading goes: just above the panel, which is centred on screen.</summary>
        public float HeadingY { get; private set; } = 4.7f;

        public void Hide() => gameObject.SetActive(false);

        public void Show(AppFlow flow)
        {
            gameObject.SetActive(true);
            var rows = flow.SetupRows;
            var setup = flow.Setup;
            rowCount = rows.Count;
            int valueRows = rowCount - 2;
            // Panel holds the value rows, then a gap, the start button and もどる.
            float height = valueRows * RowStep + 2.6f;
            float panelTop = -0.4f + height / 2f;
            HeadingY = panelTop + 0.85f;
            top = panelTop - 0.75f;
            float centerY = panelTop - height / 2f;
            panel.transform.localPosition = frame.transform.localPosition = new Vector3(0f, centerY, 0f);
            panel.transform.localScale = new Vector3(PanelWidth, height, 1f);
            frame.transform.localScale = new Vector3(PanelWidth + 0.07f, height + 0.07f, 1f);

            int selected = flow.Selection;
            startRow = backRow = -1;
            for (int i = 0; i < MaxRows; i++)
            {
                var row = i < rowCount ? rows[i] : SetupRow.Back;
                bool valueRow = i < rowCount && row != SetupRow.Start && row != SetupRow.Back;
                labels[i].gameObject.SetActive(valueRow);
                chips[i].enabled = false;
                optionCounts[i] = valueRow ? flow.OptionCount(row) : 0;
                for (int o = 0; o < MaxOptions; o++)
                {
                    bool used = o < optionCounts[i];
                    options[i * MaxOptions + o].gameObject.SetActive(used);
                    optionTexts[i * MaxOptions + o].gameObject.SetActive(used);
                }
                if (i < rowCount && row == SetupRow.Start) startRow = i;
                if (i < rowCount && row == SetupRow.Back) backRow = i;
                if (!valueRow) continue;

                float y = RowY(i);
                bool on = i == selected;
                string label = LabelFor(row);
                labels[i].text = label;
                labels[i].color = on ? (Color)CardArt.Gold : CardArt.TextSoft;
                labels[i].transform.localPosition = new Vector3(LabelX, y, 0f);
                if (row >= SetupRow.Seat1 && row <= SetupRow.Seat4)
                {
                    chips[i].enabled = true;
                    chips[i].color = Palette.Players[row - SetupRow.Seat1];
                    chips[i].transform.localPosition = new Vector3(LabelX + 0.2f, y, 0f);
                    labels[i].transform.localPosition = new Vector3(LabelX + 0.65f, y, 0f);
                }

                int count = optionCounts[i];
                int current = flow.OptionIndex(row);
                float width = OptionWidth(count);
                for (int o = 0; o < count; o++)
                {
                    var seg = options[i * MaxOptions + o];
                    var text = optionTexts[i * MaxOptions + o];
                    float x = OptionX(o, count);
                    bool chosen = o == current;
                    seg.transform.localPosition = new Vector3(x, y, 0f);
                    seg.transform.localScale = new Vector3(width, RowHeight - 0.12f, 1f);
                    seg.color = chosen ? (Color)CardArt.Gold : OptionIdle;
                    text.text = OptionName(row, o, setup);
                    text.color = chosen ? Ink : on ? CardArt.TextSoft : SoftDim;
                    text.transform.localPosition = new Vector3(x, y, 0f);
                }
            }

            // Focus band and marker on the selected value row.
            bool focusValue = selected >= 0 && selected < rowCount && selected != startRow && selected != backRow;
            focus.enabled = marker.enabled = focusValue;
            if (focusValue)
            {
                focus.transform.localPosition = new Vector3(0f, RowY(selected), 0f);
                focus.transform.localScale = new Vector3(PanelWidth - 0.4f, RowHeight, 1f);
                marker.transform.localPosition = new Vector3(-PanelWidth / 2f + 0.2f, RowY(selected), 0f);
            }

            // Start button: gold frame, filled when selected.
            float startY = RowY(startRow) - 0.35f;
            bool onStart = selected == startRow;
            startFrame.transform.localPosition = startFill.transform.localPosition = new Vector3(0f, startY, 0f);
            startFill.color = onStart ? (Color)CardArt.Gold : PanelColor;
            startText.text = setup.Solo ? "ひとりではじめる" : setup.AllCpu ? "観戦をはじめる" : "対戦をはじめる";
            startText.color = onStart ? Ink : (Color)CardArt.Gold;
            startText.transform.localPosition = new Vector3(0f, startY, 0f);

            float backY = startY - 1.05f;
            bool onBack = selected == backRow;
            backText.color = onBack ? (Color)CardArt.Gold : SoftDim;
            backText.transform.localPosition = new Vector3(0f, backY, 0f);
            backLine.enabled = onBack;
            backLine.transform.localPosition = new Vector3(0f, backY - 0.36f, 0f);
        }

        static string LabelFor(SetupRow row)
        {
            switch (row)
            {
                case SetupRow.Count: return "人数";
                case SetupRow.Level: return "CPU の強さ";
                case SetupRow.Speed: return "観戦の速さ";
                default: return $"P{row - SetupRow.Seat1 + 1}";
            }
        }

        static string OptionName(SetupRow row, int option, MatchSetup setup)
        {
            switch (row)
            {
                case SetupRow.Count: return $"{setup.MinCount + option}人";
                case SetupRow.Level: return LevelNames[option];
                case SetupRow.Speed: return $"×{MatchSetup.Speeds[option]}";
                default: return option == 0 ? "人間" : "CPU";
            }
        }

        static float OptionWidth(int count) => (OptionsRight - OptionsLeft - OptionGap * (count - 1)) / count;

        static float OptionX(int option, int count)
        {
            float w = OptionWidth(count);
            return OptionsLeft + w / 2f + option * (w + OptionGap);
        }

        float RowY(int i) => top - i * RowStep;

        /// <summary>The row under a world point (value rows, start, もどる), or -1.</summary>
        public int RowAt(Vector2 world) => HitAt(world, out _);

        /// <summary>The row under a world point, and which choice of it (-1 when not on a choice).</summary>
        public int HitAt(Vector2 world, out int option)
        {
            option = -1;
            if (!gameObject.activeInHierarchy) return -1;
            var local = world - (Vector2)transform.position;
            if (startRow >= 0)
            {
                float startY = RowY(startRow) - 0.35f;
                if (Mathf.Abs(local.y - startY) <= StartHeight / 2f + 0.05f && Mathf.Abs(local.x) <= StartWidth / 2f) return startRow;
                float backY = startY - 1.05f;
                if (Mathf.Abs(local.y - backY) <= 0.4f && Mathf.Abs(local.x) <= 1.6f) return backRow;
            }
            if (Mathf.Abs(local.x) > PanelWidth / 2f) return -1;
            for (int i = 0; i < rowCount; i++)
            {
                if (i == startRow || i == backRow) continue;
                if (Mathf.Abs(local.y - RowY(i)) > RowStep / 2f) continue;
                int count = optionCounts[i];
                float w = OptionWidth(count);
                for (int o = 0; o < count; o++)
                {
                    if (Mathf.Abs(local.x - OptionX(o, count)) <= (w + OptionGap) / 2f) option = o;
                }
                return i;
            }
            return -1;
        }

        public static SetupView Create(Transform parent)
        {
            var go = new GameObject("Setup");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<SetupView>();
            view.frame = UiText.Sprite("Frame", go.transform, null, FrameColor, Order);
            view.panel = UiText.Sprite("Panel", go.transform, null, PanelColor, Order + 1);
            view.focus = UiText.Sprite("Focus", go.transform, null, RowFocus, Order + 2);
            view.marker = UiText.Sprite("Marker", go.transform, null, CardArt.Gold, Order + 3);
            view.marker.transform.localScale = new Vector3(0.06f, RowHeight - 0.2f, 1f);
            for (int i = 0; i < MaxRows; i++)
            {
                view.labels[i] = UiText.Create($"Label{i}", go.transform, "", 60, TextAnchor.MiddleLeft, Order + 4,
                    CardArt.TextSoft, FontRole.Mincho);
                view.chips[i] = UiText.Sprite($"Chip{i}", go.transform, null, Color.white, Order + 4);
                view.chips[i].transform.localScale = new Vector3(0.32f, 0.32f, 1f);
                for (int o = 0; o < MaxOptions; o++)
                {
                    view.options[i * MaxOptions + o] = UiText.Sprite($"Option{i}_{o}", go.transform, null, OptionIdle, Order + 3);
                    view.optionTexts[i * MaxOptions + o] = UiText.Create($"OptionText{i}_{o}", go.transform, "", 52,
                        TextAnchor.MiddleCenter, Order + 4, CardArt.TextSoft);
                }
            }
            view.startFrame = UiText.Sprite("StartFrame", go.transform, null, CardArt.Gold, Order + 2);
            view.startFrame.transform.localScale = new Vector3(StartWidth + 0.07f, StartHeight + 0.07f, 1f);
            view.startFill = UiText.Sprite("StartFill", go.transform, null, PanelColor, Order + 3);
            view.startFill.transform.localScale = new Vector3(StartWidth, StartHeight, 1f);
            view.startText = UiText.Create("StartText", go.transform, "", 64, TextAnchor.MiddleCenter, Order + 4,
                CardArt.Gold, FontRole.Mincho);
            view.backText = UiText.Create("BackText", go.transform, "もどる", 56, TextAnchor.MiddleCenter, Order + 4,
                CardArt.TextSoft, FontRole.Mincho);
            view.backLine = UiText.Sprite("BackLine", go.transform, null, CardArt.Gold, Order + 4);
            view.backLine.transform.localScale = new Vector3(1.5f, 0.035f, 1f);
            go.SetActive(false);
            return view;
        }
    }
}
