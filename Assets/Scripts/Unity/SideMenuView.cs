using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The menu that slides out from the right edge of the screen while playing (007 FR-E02〜FR-E04).
    /// Hidden until the mouse reaches the edge; stays out while the mouse is over it. While hidden, a small tab with
    /// three gold lines stays at the edge so players can see where the menu is (no words, only the mark); it pulses
    /// for a moment when a match starts and brightens as the mouse comes near. Holds no rules: it only says which
    /// item a world point hits.
    /// </summary>
    public sealed class SideMenuView : MonoBehaviour
    {
        public const int ItemCount = 3;
        const float Width = 3.0f;
        const float ItemStep = 0.95f;
        const float SlideSeconds = 0.18f;
        /// <summary>Share of the screen width at the right edge that opens the menu.</summary>
        const float EdgeShare = 0.03f;
        const int Order = 110;
        const float TabWidth = 0.72f;
        const float TabHeight = 1.5f;
        // How much of the tab shows on screen; the rest hangs off the edge, so only its left corners are round.
        const float TabVisible = 0.56f;
        const float NearDistance = 2.2f;
        const float IntroSeconds = 2.6f;

        static readonly string[] Names = { "ルール", "やり直す", "タイトルへ" };
        static readonly Color Felt = new Color(0.06f, 0.15f, 0.11f, 0.95f);

        public SpriteRenderer panel;
        public SpriteRenderer edge;
        public RoundRect highlight;
        public TextMesh[] labels = new TextMesh[ItemCount];
        public Transform tab;
        public RoundRect tabFill;
        public RoundRect tabLine;
        public SpriteRenderer[] tabBars = new SpriteRenderer[3];

        // 0 = hidden, 1 = fully out.
        float shown;
        bool open;
        int hover = -1;
        // Seconds since the menu became usable (a match started); drives the pulse of the tab.
        float intro = IntroSeconds;
        bool wasAllowed;
        float glow;

        /// <summary>Whether the menu is (or is becoming) out.</summary>
        public bool IsOpen => open;

        void Awake()
        {
            panel.sprite = CardArt.Pixel;
            edge.sprite = CardArt.Pixel;
        }

        /// <summary>
        /// Called every frame. <paramref name="allowed"/> is false outside play or over the result card;
        /// <paramref name="pointer"/> is the mouse in world space, or null when there is no mouse.
        /// </summary>
        public void Tick(bool allowed, Vector2? pointer)
        {
            var cam = Camera.main;
            if (cam == null) return;
            float right = cam.transform.position.x + cam.orthographicSize * cam.aspect;
            float halfWidth = cam.orthographicSize * cam.aspect;

            if (!allowed || pointer == null) open = false;
            else
            {
                float x = pointer.Value.x;
                bool atEdge = x >= right - Mathf.Max(0.25f, halfWidth * 2f * EdgeShare);
                bool overPanel = open && x >= right - Width;
                bool overTab = x >= right - TabVisible && Mathf.Abs(pointer.Value.y - cam.transform.position.y) <= TabHeight / 2f;
                open = atEdge || overPanel || overTab;
            }

            float step = Time.unscaledDeltaTime / SlideSeconds;
            shown = Mathf.Clamp01(shown + (open ? step : -step));
            TickTab(allowed, pointer, cam, right);

            gameObject.SetActive(shown > 0f);
            if (shown <= 0f)
            {
                hover = -1;
                return;
            }

            float k = Ease.OutCubic(shown);
            transform.position = new Vector3(right + Width / 2f - Width * k, cam.transform.position.y, -2f);
            panel.transform.localScale = new Vector3(Width, cam.orthographicSize * 2f, 1f);
            edge.transform.localScale = new Vector3(0.03f, cam.orthographicSize * 2f, 1f);

            hover = open && pointer != null ? ItemAt(pointer.Value) : -1;
            highlight.gameObject.SetActive(hover >= 0);
            if (hover >= 0) highlight.Place(0f, ItemY(hover), Width - 0.4f, ItemStep - 0.16f);
            for (int i = 0; i < ItemCount; i++)
            {
                labels[i].color = i == hover ? CardArt.Ink : CardArt.TextSoft;
            }
        }

        void TickTab(bool allowed, Vector2? pointer, Camera cam, float right)
        {
            // The menu itself starts inactive, so its Awake may not have run yet.
            if (tabBars[0].sprite == null) foreach (var bar in tabBars) bar.sprite = CardArt.Pixel;
            if (allowed && !wasAllowed) intro = 0f;
            wasAllowed = allowed;
            float fade = allowed ? 1f - Ease.OutCubic(shown) : 0f;
            tab.gameObject.SetActive(fade > 0f);
            if (fade <= 0f) return;

            intro += Time.unscaledDeltaTime;
            float target = 0f;
            if (pointer != null) target = Mathf.Clamp01(1f - (right - pointer.Value.x) / NearDistance);
            // Two soft pulses right after the match starts.
            if (intro < IntroSeconds) target = Mathf.Max(target, Mathf.Sin(intro / IntroSeconds * Mathf.PI * 4f - Mathf.PI / 2f) * 0.5f + 0.5f);
            glow = Mathf.MoveTowards(glow, target, Time.unscaledDeltaTime * 4f);

            float peek = 0.1f * glow;
            tab.position = new Vector3(right - TabVisible - peek + TabWidth / 2f, cam.transform.position.y, -2f);
            tabFill.Color = Deco.WithAlpha(Felt, 0.95f * fade);
            tabLine.Color = Deco.WithAlpha(CardArt.Gold, Mathf.Lerp(0.45f, 1f, glow) * fade);
            foreach (var bar in tabBars) bar.color = Deco.WithAlpha(CardArt.Gold, Mathf.Lerp(0.6f, 1f, glow) * fade);
        }

        /// <summary>Hides at once (a new match, the title).</summary>
        public void Close()
        {
            open = false;
            shown = 0f;
            wasAllowed = false;
            tab.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>Whether a world point is on the menu while it is out (clicks there never reach the board).</summary>
        public bool Covers(Vector2 world)
        {
            if (!gameObject.activeSelf || shown < 0.5f) return false;
            return world.x >= transform.position.x - Width / 2f;
        }

        /// <summary>The item under a world point, or -1.</summary>
        public int ItemAt(Vector2 world)
        {
            if (!Covers(world)) return -1;
            float y = world.y - transform.position.y;
            for (int i = 0; i < ItemCount; i++)
            {
                if (Mathf.Abs(y - ItemY(i)) <= ItemStep / 2f) return i;
            }
            return -1;
        }

        public static SideItem ToItem(int index) => (SideItem)index;

        static float ItemY(int i) => (ItemCount - 1) / 2f * ItemStep - i * ItemStep;

        public static SideMenuView Create()
        {
            var go = new GameObject("SideMenu");
            var view = go.AddComponent<SideMenuView>();
            view.panel = UiText.Sprite("Panel", go.transform, null, Felt, Order);
            view.edge = UiText.Sprite("Edge", go.transform, null, CardArt.Gold, Order + 1);
            view.edge.transform.localPosition = new Vector3(-Width / 2f, 0f, 0f);
            view.highlight = RoundRect.Create("Highlight", go.transform, CardArt.Ivory, Order + 1, false,
                Width - 0.4f, ItemStep - 0.16f);
            for (int i = 0; i < ItemCount; i++)
            {
                view.labels[i] = UiText.Create($"Item{i}", go.transform, Names[i], 54, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft, FontRole.Mincho);
                view.labels[i].transform.localPosition = new Vector3(0f, ItemY(i), 0f);
            }
            view.tab = new GameObject("SideMenuTab").transform;
            view.tabFill = RoundRect.Create("Fill", view.tab, Felt, Order, false, TabWidth, TabHeight);
            view.tabLine = RoundRect.Create("Line", view.tab, CardArt.Gold, Order + 1, true, TabWidth, TabHeight);
            float barX = -TabWidth / 2f + TabVisible / 2f;
            for (int i = 0; i < view.tabBars.Length; i++)
            {
                view.tabBars[i] = UiText.Sprite($"Bar{i}", view.tab, null, CardArt.Gold, Order + 1);
                view.tabBars[i].transform.localPosition = new Vector3(barX, (1 - i) * 0.16f, 0f);
                view.tabBars[i].transform.localScale = new Vector3(0.26f, 0.035f, 1f);
            }
            view.tab.gameObject.SetActive(false);
            go.SetActive(false);
            return view;
        }
    }
}
