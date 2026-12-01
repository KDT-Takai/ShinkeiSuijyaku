using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Right-edge settings (002 FR-S09, FR-S13; 003 FR-H15, FR-H16): a small "設定" tab that is always visible,
    /// and a panel that slides in from the right with the five custom modes and the expectation display.
    /// Draws what MemoryGame tells it and answers which tab/row a world point hits; holds no state of its own
    /// beyond the slide.
    /// </summary>
    public sealed class SettingsPanelView : MonoBehaviour
    {
        public const float PanelWidth = 3.7f;
        const float PanelHeight = 8.2f;
        const float TabWidth = 0.62f;
        const float TabHeight = 1.9f;
        const float RowHeight = 0.72f;
        const float FirstRowY = 2.35f;
        const float ExpectationGap = 0.35f;
        const int Order = 140;

        static readonly string[] ModeLabels = { "OFF", "ノーマル", "先バレモード", "先読みチャンス", "メリハリ" };

        public Transform root;
        public SpriteRenderer panel;
        public SpriteRenderer edge;
        public SpriteRenderer tab;
        public SpriteRenderer tabEdge;
        public TextMesh tabLabel;
        public TextMesh title;
        public SpriteRenderer highlight;
        public SpriteRenderer divider;
        public TextMesh[] options = new TextMesh[SettingsMenu.RowCount];
        public TextMesh[] marks = new TextMesh[SettingsMenu.RowCount];
        public TextMesh help;

        float rightEdge = 10.67f;
        float openAmount;
        bool open;

        float OpenX => rightEdge - PanelWidth / 2f;
        // Closed: the panel is off-screen and only the tab shows, its right side on the screen edge.
        float ClosedX => rightEdge + PanelWidth / 2f + 0.05f;

        void Awake()
        {
            foreach (var r in new[] { panel, edge, tab, tabEdge, highlight, divider }) r.sprite = CardArt.Pixel;
            Place();
        }

        /// <summary>Shows the menu state (follows SettingsMenu).</summary>
        public void Set(bool isOpen, int selection, CustomMode mode, bool showExpectation)
        {
            open = isOpen;
            for (int i = 0; i < SettingsMenu.ExpectationRow; i++)
            {
                bool chosen = i == (int)mode;
                options[i].color = chosen ? (Color)CardArt.Gold : CardArt.TextSoft;
                marks[i].text = chosen ? "●" : "";
            }
            var row = options[SettingsMenu.ExpectationRow];
            row.text = showExpectation ? "期待度表示　ON" : "期待度表示　OFF";
            row.color = showExpectation ? (Color)CardArt.Gold : CardArt.TextSoft;
            marks[SettingsMenu.ExpectationRow].text = "";
            highlight.transform.localPosition = new Vector3(0.05f, RowY(Mathf.Clamp(selection, 0, SettingsMenu.RowCount - 1)), 0f);
        }

        void Update()
        {
            openAmount = Mathf.MoveTowards(openAmount, open ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
            Place();
        }

        void Place()
        {
            // Follow the screen's right edge every frame: the Game view can be any shape and can be resized.
            var cam = Camera.main;
            if (cam != null) rightEdge = cam.transform.position.x + cam.orthographicSize * cam.aspect;
            float k = Ease.OutCubic(openAmount);
            root.position = new Vector3(Mathf.Lerp(ClosedX, OpenX, k), -0.4f, -1f);
            tabLabel.text = open ? "閉\nじ\nる" : "設\n定";
        }

        static float RowY(int index) =>
            FirstRowY - index * RowHeight - (index >= SettingsMenu.ExpectationRow ? ExpectationGap : 0f);

        Vector2 TabCentre => (Vector2)root.position + new Vector2(-PanelWidth / 2f - TabWidth / 2f, 0f);

        /// <summary>Whether a world point is on the tab.</summary>
        public bool HitTab(Vector2 world)
        {
            var c = TabCentre;
            return Mathf.Abs(world.x - c.x) <= TabWidth / 2f && Mathf.Abs(world.y - c.y) <= TabHeight / 2f;
        }

        /// <summary>Row under a world point (0..5), or -1. Only while the panel is fully open.</summary>
        public int OptionAt(Vector2 world)
        {
            if (!open || openAmount < 0.99f) return -1;
            var local = world - (Vector2)root.position;
            if (Mathf.Abs(local.x) > PanelWidth / 2f) return -1;
            for (int i = 0; i < SettingsMenu.RowCount; i++)
            {
                if (Mathf.Abs(local.y - RowY(i)) <= RowHeight / 2f) return i;
            }
            return -1;
        }

        /// <summary>Whether a world point is anywhere on the open panel (clicks there never reach the board).</summary>
        public bool Covers(Vector2 world)
        {
            if (openAmount <= 0.01f) return false;
            var local = world - (Vector2)root.position;
            return Mathf.Abs(local.x) <= PanelWidth / 2f && Mathf.Abs(local.y) <= PanelHeight / 2f;
        }

        public static SettingsPanelView Create()
        {
            var go = new GameObject("Settings");
            var view = go.AddComponent<SettingsPanelView>();
            view.root = go.transform;

            var felt = new Color(0.07f, 0.17f, 0.13f, 0.97f);
            view.panel = UiText.Sprite("Panel", go.transform, null, felt, Order);
            view.panel.transform.localScale = new Vector3(PanelWidth, PanelHeight, 1f);
            view.edge = UiText.Sprite("Edge", go.transform, null, CardArt.Gold, Order + 1);
            view.edge.transform.localPosition = new Vector3(-PanelWidth / 2f, 0f, 0f);
            view.edge.transform.localScale = new Vector3(0.03f, PanelHeight, 1f);

            float tabX = -PanelWidth / 2f - TabWidth / 2f;
            view.tab = UiText.Sprite("Tab", go.transform, null, felt, Order);
            view.tab.transform.localPosition = new Vector3(tabX, 0f, 0f);
            view.tab.transform.localScale = new Vector3(TabWidth, TabHeight, 1f);
            view.tabEdge = UiText.Sprite("TabEdge", go.transform, null, CardArt.Gold, Order + 1);
            view.tabEdge.transform.localPosition = new Vector3(tabX - TabWidth / 2f, 0f, 0f);
            view.tabEdge.transform.localScale = new Vector3(0.03f, TabHeight, 1f);
            view.tabLabel = UiText.Create("TabLabel", go.transform, "設\n定", 40, TextAnchor.MiddleCenter, Order + 2, CardArt.Gold, FontRole.Mincho);
            view.tabLabel.transform.localPosition = new Vector3(tabX, 0f, 0f);
            view.tabLabel.lineSpacing = 0.9f;

            view.title = UiText.Create("Title", go.transform, "カスタム", 48, TextAnchor.MiddleCenter, Order + 2, CardArt.TextSoft, FontRole.Mincho);
            view.title.transform.localPosition = new Vector3(0.05f, 3.35f, 0f);

            view.highlight = UiText.Sprite("Highlight", go.transform, null, new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.16f), Order + 1);
            view.highlight.transform.localScale = new Vector3(PanelWidth - 0.4f, RowHeight - 0.08f, 1f);

            view.divider = UiText.Sprite("Divider", go.transform, null, new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.6f), Order + 1);
            view.divider.transform.localPosition = new Vector3(0.05f, (RowY(SettingsMenu.ExpectationRow - 1) + RowY(SettingsMenu.ExpectationRow)) / 2f, 0f);
            view.divider.transform.localScale = new Vector3(PanelWidth - 0.7f, 0.02f, 1f);

            for (int i = 0; i < SettingsMenu.RowCount; i++)
            {
                bool expectation = i == SettingsMenu.ExpectationRow;
                view.marks[i] = UiText.Create($"Mark{i}", go.transform, "", 28, TextAnchor.MiddleCenter, Order + 2, CardArt.Gold);
                view.marks[i].transform.localPosition = new Vector3(-1.4f, RowY(i), 0f);
                view.options[i] = UiText.Create($"Option{i}", go.transform, expectation ? "期待度表示　OFF" : ModeLabels[i],
                    expectation ? 38 : 42, TextAnchor.MiddleLeft, Order + 2, CardArt.TextSoft);
                view.options[i].transform.localPosition = new Vector3(expectation ? -1.4f : -1.15f, RowY(i), 0f);
            }

            view.help = UiText.Create("Help", go.transform, "上下キー　選ぶ\nSpace　決定\nTab　閉じる", 34, TextAnchor.MiddleCenter, Order + 2,
                new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.85f));
            view.help.transform.localPosition = new Vector3(0.05f, -3.2f, 0f);
            view.help.lineSpacing = 1.25f;
            return view;
        }
    }
}
