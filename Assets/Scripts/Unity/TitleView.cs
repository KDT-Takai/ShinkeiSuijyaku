using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The choices on the title screen: three panels side by side (クラシック, ポーカー衰弱, ルール), each with real
    /// cards, a name and one line. All panels share one size and one thin frame; the chosen one only turns its frame
    /// and name gold and lifts its cards a little. Holds no rules: it draws the selection AppFlow gives it and says
    /// which item a world point hits. Cards are built with the scene so their Awake sees every part.
    /// </summary>
    public sealed class TitleView : MonoBehaviour
    {
        public const int ItemCount = 3;
        const int Order = 121;
        const float PanelWidth = 4.9f;
        const float PanelHeight = 4.9f;
        const float PanelStep = 5.4f;
        const float PanelY = -0.8f;
        const float Edge = 0.035f;
        const float ArtY = 0.6f;
        const float CardScale = 0.78f;
        const int MaxCards = 5;

        static readonly string[] Names = { "クラシック", "ポーカー衰弱", "ルール" };
        static readonly string[] Captions = { "同じ数字を2枚そろえる", "役をつくって勝負する", "遊び方と役の一覧" };
        // Card codes per panel; "" is a face-down card.
        static readonly string[][] Art =
        {
            new[] { "", "HQ", "SQ" },
            new[] { "S10", "SJ", "SQ", "SK", "SA" },
            new[] { "", "", "", "HA" },
        };

        static readonly Color PanelColor = new Color(0.05f, 0.13f, 0.10f, 0.92f);
        static readonly Color FrameIdle = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.25f);
        static readonly Color CaptionIdle = new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.6f);

        public SpriteRenderer[] frames = new SpriteRenderer[ItemCount];
        public SpriteRenderer[] panels = new SpriteRenderer[ItemCount];
        public TextMesh[] names = new TextMesh[ItemCount];
        public TextMesh[] captions = new TextMesh[ItemCount];
        public CardView[] cards = new CardView[ItemCount * MaxCards];

        int selection;
        // How far each panel is "chosen" (0..1), eased toward the selection; only lifts the cards.
        readonly float[] chosen = new float[ItemCount];
        bool dealt;

        void Awake()
        {
            foreach (var r in frames) r.sprite = CardArt.Pixel;
            foreach (var r in panels) r.sprite = CardArt.Pixel;
        }

        public void Hide() => gameObject.SetActive(false);

        public void Show(int selected)
        {
            gameObject.SetActive(true);
            if (!dealt)
            {
                Deal();
                for (int m = 0; m < ItemCount; m++) chosen[m] = m == selected ? 1f : 0f;
            }
            selection = selected;
            for (int m = 0; m < ItemCount; m++)
            {
                bool on = m == selected;
                frames[m].color = on ? (Color)CardArt.Gold : FrameIdle;
                names[m].color = on ? (Color)CardArt.Gold : CardArt.TextSoft;
                captions[m].color = on ? CardArt.TextSoft : CaptionIdle;
            }
            Layout();
        }

        void Deal()
        {
            dealt = true;
            for (int m = 0; m < ItemCount; m++)
            {
                for (int i = 0; i < MaxCards; i++)
                {
                    var card = cards[m * MaxCards + i];
                    bool used = i < Art[m].Length;
                    card.gameObject.SetActive(used);
                    if (!used) continue;
                    string code = Art[m][i];
                    card.ShowStill(code.Length > 0 ? RulesView.Id(code) : 0, Order + 2 + i, code.Length > 0);
                }
            }
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / 0.2f;
            for (int m = 0; m < ItemCount; m++) chosen[m] = Mathf.MoveTowards(chosen[m], m == selection ? 1f : 0f, step);
            Layout();
        }

        static float PanelX(int m) => (m - (ItemCount - 1) / 2f) * PanelStep;

        void Layout()
        {
            for (int m = 0; m < ItemCount; m++)
            {
                float x = PanelX(m);
                float lift = 0.12f * Ease.OutCubic(chosen[m]);
                int n = Art[m].Length;
                bool stack = m == 2;
                for (int i = 0; i < n; i++)
                {
                    var card = cards[m * MaxCards + i].transform;
                    card.localScale = new Vector3(CardScale, CardScale, 1f);
                    if (stack)
                    {
                        // A squared-up deck with its top card turned over.
                        float o = i - (n - 1) / 2f;
                        card.localPosition = new Vector3(x + o * 0.09f, PanelY + ArtY + lift + o * 0.07f, 0f);
                        card.localRotation = Quaternion.Euler(0f, 0f, i == n - 1 ? -8f : 0f);
                        if (i == n - 1) card.localPosition += new Vector3(0.35f, -0.05f, 0f);
                    }
                    else
                    {
                        float t = i - (n - 1) / 2f;
                        card.localPosition = new Vector3(x + t * 0.5f, PanelY + ArtY + lift - 0.04f * t * t, 0f);
                        card.localRotation = Quaternion.Euler(0f, 0f, -t * 8f);
                    }
                }
            }
        }

        /// <summary>The panel under a world point (0 クラシック, 1 ポーカー衰弱, 2 ルール), or -1.</summary>
        public int ItemAt(Vector2 world)
        {
            if (!gameObject.activeInHierarchy) return -1;
            var local = world - (Vector2)transform.position;
            if (Mathf.Abs(local.y - PanelY) > PanelHeight / 2f) return -1;
            for (int m = 0; m < ItemCount; m++)
            {
                if (Mathf.Abs(local.x - PanelX(m)) <= PanelWidth / 2f) return m;
            }
            return -1;
        }

        public static TitleView Create(Transform parent)
        {
            var go = new GameObject("TitleChoices");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TitleView>();
            for (int m = 0; m < ItemCount; m++)
            {
                float x = PanelX(m);
                view.frames[m] = UiText.Sprite($"Frame{m}", go.transform, null, FrameIdle, Order);
                view.frames[m].transform.localPosition = new Vector3(x, PanelY, 0f);
                view.frames[m].transform.localScale = new Vector3(PanelWidth + Edge * 2f, PanelHeight + Edge * 2f, 1f);
                view.panels[m] = UiText.Sprite($"Panel{m}", go.transform, null, PanelColor, Order + 1);
                view.panels[m].transform.localPosition = new Vector3(x, PanelY, 0f);
                view.panels[m].transform.localScale = new Vector3(PanelWidth, PanelHeight, 1f);
                view.names[m] = UiText.Create($"Name{m}", go.transform, Names[m], 80, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft, FontRole.Mincho);
                view.names[m].transform.localPosition = new Vector3(x, PanelY - 1.2f, 0f);
                view.captions[m] = UiText.Create($"Caption{m}", go.transform, Captions[m], 46, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft);
                view.captions[m].transform.localPosition = new Vector3(x, PanelY - 1.85f, 0f);
                for (int i = 0; i < MaxCards; i++)
                {
                    var card = CardView.Create($"Art{m}_{i}", Vector3.zero);
                    card.transform.SetParent(go.transform, false);
                    view.cards[m * MaxCards + i] = card;
                }
            }
            go.SetActive(false);
            return view;
        }
    }
}
