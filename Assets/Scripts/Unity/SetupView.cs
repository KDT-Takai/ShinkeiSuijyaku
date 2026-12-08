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
        const float RowStep = 0.88f;
        // 人数, every seat, CPU の強さ and 観戦の速さ: the most value rows there can be. The panel is always this
        // size and the start button always sits below the last of them, so nothing moves when rows come and go.
        const int MaxValueRows = 1 + MatchSetup.MaxPlayers + 2;
        const float PanelHeight = MaxValueRows * RowStep + 3.3f;
        const float PanelCenterY = -0.725f;
        const float PanelTop = PanelCenterY + PanelHeight / 2f;
        const float Top = PanelTop - 0.98f;
        const float StartY = Top - MaxValueRows * RowStep - 0.35f;
        // もどる sits clear of the start button above and of the frame below.
        const float BackY = StartY - 1.2f;
        const float RowHeight = 0.74f;
        const float LabelX = -5.5f;
        const float OptionsLeft = -1.2f;
        const float OptionsRight = 5.6f;
        const float OptionGap = 0.12f;
        const float StartWidth = 6.4f;
        const float StartHeight = 0.86f;

        static readonly string[] LevelNames = { "弱い", "普通", "強い" };
        static readonly Color RowFocus = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.07f);
        static readonly Color Ink = CardArt.Ink;
        static readonly Color SoftDim = Deco.SoftDim;

        public FramedPanel panel;
        public RoundRect focus;
        public TextMesh marker;
        public TextMesh[] labels = new TextMesh[MaxRows];
        public RoundRect[] chips = new RoundRect[MaxRows];
        public RoundRect[] options = new RoundRect[MaxRows * MaxOptions];
        public RoundRect[] optionLines = new RoundRect[MaxRows * MaxOptions];
        public TextMesh[] optionTexts = new TextMesh[MaxRows * MaxOptions];
        public RoundRect startLine;
        public RoundRect startFill;
        public TextMesh startText;
        public RoundRect backFill;
        public TextMesh backText;

        // Layout of what is on screen, for hit tests.
        int rowCount;
        readonly SetupRow[] shownRows = new SetupRow[MaxRows];
        int startRow = -1;
        int backRow = -1;
        readonly int[] optionCounts = new int[MaxRows];

        /// <summary>Where the screen heading goes: just above the panel, which is centred on screen.</summary>
        public float HeadingY => PanelTop + 1.25f;

        public void Hide() => gameObject.SetActive(false);

        public void Show(AppFlow flow)
        {
            gameObject.SetActive(true);
            var rows = flow.SetupRows;
            var setup = flow.Setup;
            rowCount = rows.Count;
            panel.transform.localPosition = new Vector3(0f, PanelCenterY, 0f);
            panel.Layout(PanelWidth, PanelHeight);

            int selected = flow.Selection;
            startRow = backRow = -1;
            for (int i = 0; i < MaxRows; i++)
            {
                var row = i < rowCount ? rows[i] : SetupRow.Back;
                shownRows[i] = row;
                bool valueRow = i < rowCount && row != SetupRow.Start && row != SetupRow.Back;
                labels[i].gameObject.SetActive(valueRow);
                chips[i].gameObject.SetActive(false);
                optionCounts[i] = valueRow ? flow.OptionCount(row) : 0;
                for (int o = 0; o < MaxOptions; o++)
                {
                    bool used = o < optionCounts[i];
                    options[i * MaxOptions + o].gameObject.SetActive(used);
                    optionLines[i * MaxOptions + o].gameObject.SetActive(used);
                    optionTexts[i * MaxOptions + o].gameObject.SetActive(used);
                }
                if (i < rowCount && row == SetupRow.Start) startRow = i;
                if (i < rowCount && row == SetupRow.Back) backRow = i;
                if (!valueRow) continue;

                float y = RowY(row);
                bool on = i == selected;
                string label = LabelFor(row);
                labels[i].text = label;
                labels[i].color = on ? (Color)CardArt.Gold : CardArt.TextSoft;
                labels[i].transform.localPosition = new Vector3(LabelX, y, 0f);
                if (row >= SetupRow.Seat1 && row <= SetupRow.Seat4)
                {
                    chips[i].gameObject.SetActive(true);
                    chips[i].Color = Palette.Players[row - SetupRow.Seat1];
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
                    // The chosen value is an ivory chip, like a card turned face up; the rest are hairline outlines.
                    seg.Place(x, y, width, RowHeight - 0.1f);
                    seg.Color = chosen ? CardArt.Ivory : Color.clear;
                    var line = optionLines[i * MaxOptions + o];
                    line.Place(x, y, width, RowHeight - 0.1f);
                    line.Color = chosen ? Color.clear : on ? Deco.GoldDim : Deco.GoldFaint;
                    text.text = OptionName(row, o, setup);
                    text.color = chosen ? Ink : on ? CardArt.TextSoft : SoftDim;
                    text.transform.localPosition = new Vector3(x, y, 0f);
                }
            }

            // Focus band and marker on the selected value row.
            bool focusValue = selected >= 0 && selected < rowCount && selected != startRow && selected != backRow;
            focus.gameObject.SetActive(focusValue);
            marker.gameObject.SetActive(focusValue);
            if (focusValue)
            {
                float y = RowY(shownRows[selected]);
                focus.Place(0f, y, PanelWidth - 0.5f, RowHeight + 0.04f);
                marker.transform.localPosition = new Vector3(-PanelWidth / 2f + 0.5f, y, 0f);
            }

            // Start: a gold-lined button that turns into an ivory card when chosen.
            float startY = StartY;
            bool onStart = selected == startRow;
            startLine.Place(0f, startY, StartWidth, StartHeight);
            startFill.Place(0f, startY, StartWidth, StartHeight);
            startLine.Color = onStart ? Color.clear : (Color)CardArt.Gold;
            startFill.Color = onStart ? CardArt.Ivory : Color.clear;
            startText.text = setup.Solo ? "ひとりではじめる" : setup.AllCpu ? "観戦をはじめる" : "対戦をはじめる";
            startText.color = onStart ? Ink : (Color)CardArt.Gold;
            startText.transform.localPosition = new Vector3(0f, startY, 0f);

            float backY = BackY;
            bool onBack = selected == backRow;
            backText.color = onBack ? Ink : SoftDim;
            backText.transform.localPosition = new Vector3(0f, backY, 0f);
            backFill.Place(0f, backY, 2.6f, 0.66f);
            backFill.Color = onBack ? CardArt.Ivory : Color.clear;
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

        // Every setting has its own fixed line (人数, P1〜P4, CPU の強さ, 観戦の速さ, in SetupRow order), so a row
        // never moves when others appear or go; lines of hidden settings stay empty.
        static float RowY(SetupRow row) => Top - (int)row * RowStep;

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
                float startY = StartY;
                if (Mathf.Abs(local.y - startY) <= StartHeight / 2f + 0.05f && Mathf.Abs(local.x) <= StartWidth / 2f) return startRow;
                float backY = BackY;
                if (Mathf.Abs(local.y - backY) <= 0.4f && Mathf.Abs(local.x) <= 1.6f) return backRow;
            }
            if (Mathf.Abs(local.x) > PanelWidth / 2f) return -1;
            for (int i = 0; i < rowCount; i++)
            {
                if (i == startRow || i == backRow) continue;
                if (Mathf.Abs(local.y - RowY(shownRows[i])) > RowStep / 2f) continue;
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
            view.panel = FramedPanel.Create("Panel", go.transform, Order, "♦", true);
            view.focus = RoundRect.Create("Focus", go.transform, RowFocus, Order + 2, false);
            view.marker = UiText.Create("Marker", go.transform, "♦", 34, TextAnchor.MiddleCenter, Order + 4, CardArt.Gold);
            for (int i = 0; i < MaxRows; i++)
            {
                view.labels[i] = UiText.Create($"Label{i}", go.transform, "", 60, TextAnchor.MiddleLeft, Order + 4,
                    CardArt.TextSoft, FontRole.Mincho);
                view.chips[i] = RoundRect.Create($"Chip{i}", go.transform, Color.white, Order + 4, false, 0.44f, 0.44f);
                for (int o = 0; o < MaxOptions; o++)
                {
                    view.options[i * MaxOptions + o] = RoundRect.Create($"Option{i}_{o}", go.transform, Color.clear, Order + 3, false);
                    view.optionLines[i * MaxOptions + o] = RoundRect.Create($"OptionLine{i}_{o}", go.transform, Deco.GoldFaint, Order + 3, true);
                    view.optionTexts[i * MaxOptions + o] = UiText.Create($"OptionText{i}_{o}", go.transform, "", 54,
                        TextAnchor.MiddleCenter, Order + 4, CardArt.TextSoft, FontRole.Mincho);
                }
            }
            view.startLine = RoundRect.Create("StartLine", go.transform, CardArt.Gold, Order + 3, true, StartWidth, StartHeight);
            view.startFill = RoundRect.Create("StartFill", go.transform, Color.clear, Order + 3, false, StartWidth, StartHeight);
            view.startText = UiText.Create("StartText", go.transform, "", 64, TextAnchor.MiddleCenter, Order + 4,
                CardArt.Gold, FontRole.Mincho);
            view.backFill = RoundRect.Create("BackFill", go.transform, Color.clear, Order + 3, false);
            view.backText = UiText.Create("BackText", go.transform, "もどる", 54, TextAnchor.MiddleCenter, Order + 4,
                CardArt.TextSoft, FontRole.Mincho);
            go.SetActive(false);
            return view;
        }
    }
}
