using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The choices on the title screen: the two modes as panels side by side, each with a fan of real cards,
    /// and ルール under them. The chosen panel gets a gold frame and its fan opens. Holds no rules: it draws the
    /// selection AppFlow gives it and says which item a world point hits (0 クラシック, 1 ポーカー衰弱, 2 ルール).
    /// Cards are built with the scene so their Awake sees every part.
    /// </summary>
    public sealed class TitleView : MonoBehaviour
    {
        public const int ItemCount = 3;
        const int Order = 121;
        const float PanelWidth = 6.2f;
        const float PanelHeight = 5.0f;
        const float PanelX = 3.5f;
        const float PanelY = -0.75f;
        const float FanY = 0.55f;
        const float CardScale = 0.85f;
        const float RulesY = -4.25f;
        const float RulesHalfWidth = 1.8f;
        const float RulesHalfHeight = 0.55f;
        const int MaxFan = 5;

        static readonly string[] Names = { "クラシック", "ポーカー衰弱" };
        static readonly string[] Captions = { "同じ数字を2枚そろえる", "めくって役をつくり、勝負する" };
        // Card codes per mode; "" is a face-down card.
        static readonly string[][] Fans =
        {
            new[] { "", "HQ", "SQ" },
            new[] { "S10", "SJ", "SQ", "SK", "SA" },
        };

        static readonly Color PanelColor = new Color(0.05f, 0.13f, 0.10f, 0.92f);

        public SpriteRenderer[] frames = new SpriteRenderer[2];
        public SpriteRenderer[] panels = new SpriteRenderer[2];
        public TextMesh[] names = new TextMesh[2];
        public TextMesh[] captions = new TextMesh[2];
        public CardView[] cards = new CardView[2 * MaxFan];
        public TextMesh rulesLabel;
        public SpriteRenderer rulesLine;

        int selection;
        // How far each panel is "chosen" (0..1), eased toward the selection.
        readonly float[] chosen = new float[2];
        bool dealt;

        void Awake()
        {
            foreach (var r in frames) r.sprite = CardArt.Pixel;
            foreach (var r in panels) r.sprite = CardArt.Pixel;
            rulesLine.sprite = CardArt.Pixel;
        }

        public void Hide() => gameObject.SetActive(false);

        public void Show(int selected)
        {
            gameObject.SetActive(true);
            if (!dealt)
            {
                Deal();
                for (int m = 0; m < 2; m++) chosen[m] = m == selected ? 1f : 0f;
            }
            selection = selected;
            for (int m = 0; m < 2; m++)
            {
                names[m].color = m == selected ? (Color)CardArt.Gold : CardArt.TextSoft;
                captions[m].color = m == selected ? CardArt.TextSoft : new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.6f);
            }
            bool onRules = selected == 2;
            rulesLabel.color = onRules ? (Color)CardArt.Gold : CardArt.TextSoft;
            rulesLine.enabled = onRules;
            Layout();
        }

        void Deal()
        {
            dealt = true;
            for (int m = 0; m < 2; m++)
            {
                for (int i = 0; i < MaxFan; i++)
                {
                    var card = cards[m * MaxFan + i];
                    bool used = i < Fans[m].Length;
                    card.gameObject.SetActive(used);
                    if (!used) continue;
                    string code = Fans[m][i];
                    card.ShowStill(code.Length > 0 ? RulesView.Id(code) : 0, Order + 2 + i, code.Length > 0);
                }
            }
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / 0.2f;
            for (int m = 0; m < 2; m++) chosen[m] = Mathf.MoveTowards(chosen[m], m == selection ? 1f : 0f, step);
            Layout();
        }

        void Layout()
        {
            for (int m = 0; m < 2; m++)
            {
                float k = Ease.OutCubic(chosen[m]);
                float x = m == 0 ? -PanelX : PanelX;
                float grow = 1f + 0.03f * k;
                panels[m].transform.localPosition = new Vector3(x, PanelY, 0f);
                panels[m].transform.localScale = new Vector3(PanelWidth * grow, PanelHeight * grow, 1f);
                float edge = 0.05f + 0.04f * k;
                frames[m].transform.localPosition = new Vector3(x, PanelY, 0f);
                frames[m].transform.localScale = new Vector3(PanelWidth * grow + edge * 2f, PanelHeight * grow + edge * 2f, 1f);
                frames[m].color = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, Mathf.Lerp(0.22f, 0.95f, k));

                // The fan opens and rises a little when chosen.
                int n = Fans[m].Length;
                float spread = Mathf.Lerp(0.55f, 0.78f, k);
                float angle = Mathf.Lerp(7f, 11f, k);
                for (int i = 0; i < n; i++)
                {
                    float t = i - (n - 1) / 2f;
                    var card = cards[m * MaxFan + i].transform;
                    card.localPosition = new Vector3(x + t * spread, PanelY + FanY + 0.12f * k - 0.05f * t * t, 0f);
                    card.localRotation = Quaternion.Euler(0f, 0f, -t * angle);
                    card.localScale = new Vector3(CardScale, CardScale, 1f);
                }
            }
        }

        /// <summary>The item under a world point (0, 1 the modes, 2 ルール), or -1.</summary>
        public int ItemAt(Vector2 world)
        {
            if (!gameObject.activeInHierarchy) return -1;
            var local = world - (Vector2)transform.position;
            if (Mathf.Abs(local.y - PanelY) <= PanelHeight / 2f)
            {
                if (Mathf.Abs(local.x + PanelX) <= PanelWidth / 2f) return 0;
                if (Mathf.Abs(local.x - PanelX) <= PanelWidth / 2f) return 1;
            }
            if (Mathf.Abs(local.y - RulesY) <= RulesHalfHeight && Mathf.Abs(local.x) <= RulesHalfWidth) return 2;
            return -1;
        }

        public static TitleView Create(Transform parent)
        {
            var go = new GameObject("TitleChoices");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TitleView>();
            for (int m = 0; m < 2; m++)
            {
                float x = m == 0 ? -PanelX : PanelX;
                view.frames[m] = UiText.Sprite($"Frame{m}", go.transform, null, CardArt.Gold, Order);
                view.panels[m] = UiText.Sprite($"Panel{m}", go.transform, null, PanelColor, Order + 1);
                view.names[m] = UiText.Create($"Name{m}", go.transform, Names[m], 88, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft, FontRole.Mincho);
                view.names[m].transform.localPosition = new Vector3(x, PanelY - 1.25f, 0f);
                view.captions[m] = UiText.Create($"Caption{m}", go.transform, Captions[m], 48, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft);
                view.captions[m].transform.localPosition = new Vector3(x, PanelY - 1.95f, 0f);
                for (int i = 0; i < MaxFan; i++)
                {
                    var card = CardView.Create($"Fan{m}_{i}", Vector3.zero);
                    card.transform.SetParent(go.transform, false);
                    view.cards[m * MaxFan + i] = card;
                }
            }
            view.rulesLabel = UiText.Create("Rules", go.transform, "ルール", 84, TextAnchor.MiddleCenter, Order + 2,
                CardArt.TextSoft, FontRole.Mincho);
            view.rulesLabel.transform.localPosition = new Vector3(0f, RulesY, 0f);
            view.rulesLine = UiText.Sprite("RulesLine", go.transform, null, CardArt.Gold, Order + 2);
            view.rulesLine.transform.localPosition = new Vector3(0f, RulesY - 0.5f, 0f);
            view.rulesLine.transform.localScale = new Vector3(2.0f, 0.04f, 1f);
            go.SetActive(false);
            return view;
        }
    }
}
