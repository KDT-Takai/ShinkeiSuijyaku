using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The menu that slides out from the right edge of the screen while playing (007 FR-E02〜FR-E04).
    /// Hidden until the mouse reaches the edge; stays out while the mouse is over it. Holds no rules: it only says
    /// which item a world point hits.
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

        static readonly string[] Names = { "ルール", "やり直す", "タイトルへ" };
        static readonly Color Felt = new Color(0.06f, 0.15f, 0.11f, 0.95f);

        public SpriteRenderer panel;
        public SpriteRenderer edge;
        public SpriteRenderer highlight;
        public TextMesh[] labels = new TextMesh[ItemCount];

        // 0 = hidden, 1 = fully out.
        float shown;
        bool open;
        int hover = -1;

        /// <summary>Whether the menu is (or is becoming) out.</summary>
        public bool IsOpen => open;

        void Awake()
        {
            panel.sprite = CardArt.Pixel;
            edge.sprite = CardArt.Pixel;
            highlight.sprite = CardArt.Pixel;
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
                open = atEdge || overPanel;
            }

            float step = Time.unscaledDeltaTime / SlideSeconds;
            shown = Mathf.Clamp01(shown + (open ? step : -step));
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
            if (hover >= 0) highlight.transform.localPosition = new Vector3(0f, ItemY(hover), 0f);
            for (int i = 0; i < ItemCount; i++)
            {
                labels[i].color = i == hover ? (Color)CardArt.Gold : CardArt.TextSoft;
            }
        }

        /// <summary>Hides at once (a new match, the title).</summary>
        public void Close()
        {
            open = false;
            shown = 0f;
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
            view.highlight = UiText.Sprite("Highlight", go.transform, null,
                new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.16f), Order + 1);
            view.highlight.transform.localScale = new Vector3(Width - 0.3f, ItemStep - 0.12f, 1f);
            for (int i = 0; i < ItemCount; i++)
            {
                view.labels[i] = UiText.Create($"Item{i}", go.transform, Names[i], 54, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft, FontRole.Mincho);
                view.labels[i].transform.localPosition = new Vector3(0f, ItemY(i), 0f);
            }
            go.SetActive(false);
            return view;
        }
    }
}
