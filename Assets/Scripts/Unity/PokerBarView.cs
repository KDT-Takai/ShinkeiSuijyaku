using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The line above the board in ポーカー衰弱 (006 FR-P13, FR-P26): the hand the turned cards make, and the
    /// 「勝負」「もう1枚」 buttons while a human is turning cards. Answers which button a world point hits.
    /// </summary>
    public sealed class PokerBarView : MonoBehaviour
    {
        public const int CallButton = 0;
        public const int MoreButton = 1;

        const float ButtonWidth = 2.0f;
        const float ButtonHeight = 0.62f;
        const int Order = 30;
        static readonly float[] ButtonX = { 4.7f, 6.95f };
        static readonly Color Felt = new Color(0.07f, 0.17f, 0.13f, 0.92f);

        public TextMesh hand;
        public SpriteRenderer[] plates = new SpriteRenderer[2];
        public SpriteRenderer[] edges = new SpriteRenderer[2];
        public TextMesh[] labels = new TextMesh[2];

        bool buttonsShown;
        bool callEnabled;

        void Awake()
        {
            foreach (var r in plates) r.sprite = CardArt.Pixel;
            foreach (var r in edges) r.sprite = CardArt.Pixel;
        }

        /// <summary>
        /// Draws the bar. <paramref name="handText"/> is empty when nothing is to be said; the buttons show only while
        /// a human is turning cards, and 勝負 is dimmed until two cards are up. <paramref name="hover"/> is the button
        /// under the mouse, or -1.
        /// </summary>
        public void Show(bool visible, string handText, bool buttons, bool canCall, int hover)
        {
            gameObject.SetActive(visible);
            if (!visible) return;
            hand.text = handText;
            buttonsShown = buttons;
            callEnabled = canCall;
            for (int i = 0; i < 2; i++)
            {
                bool enabled = i == MoreButton || canCall;
                bool lit = enabled && hover == i;
                plates[i].gameObject.SetActive(buttons);
                edges[i].gameObject.SetActive(buttons);
                labels[i].gameObject.SetActive(buttons);
                plates[i].color = lit ? new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.3f) : Felt;
                edges[i].color = enabled ? (Color)CardArt.Gold : new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.3f);
                var soft = CardArt.TextSoft;
                labels[i].color = lit ? (Color)CardArt.Gold : enabled ? soft : new Color(soft.r, soft.g, soft.b, 0.35f);
            }
        }

        /// <summary>The enabled button under a world point (<see cref="CallButton"/> or <see cref="MoreButton"/>), or -1.</summary>
        public int ButtonAt(Vector2 world)
        {
            if (!gameObject.activeSelf || !buttonsShown) return -1;
            for (int i = 0; i < 2; i++)
            {
                if (i == CallButton && !callEnabled) continue;
                var local = world - (Vector2)transform.position - new Vector2(ButtonX[i], 0f);
                if (Mathf.Abs(local.x) <= ButtonWidth / 2f && Mathf.Abs(local.y) <= ButtonHeight / 2f) return i;
            }
            return -1;
        }

        public static PokerBarView Create(Vector3 position)
        {
            var go = new GameObject("PokerBar");
            go.transform.position = position;
            var view = go.AddComponent<PokerBarView>();
            view.hand = UiText.Create("Hand", go.transform, "", 52, TextAnchor.MiddleCenter, Order,
                CardArt.TextSoft, FontRole.Mincho);
            string[] names = { "勝負", "もう1枚" };
            for (int i = 0; i < 2; i++)
            {
                var x = ButtonX[i];
                view.plates[i] = UiText.Sprite($"Plate{i}", go.transform, null, Felt, Order);
                view.plates[i].transform.localPosition = new Vector3(x, 0f, 0f);
                view.plates[i].transform.localScale = new Vector3(ButtonWidth, ButtonHeight, 1f);
                view.edges[i] = UiText.Sprite($"Edge{i}", go.transform, null, CardArt.Gold, Order + 1);
                view.edges[i].transform.localPosition = new Vector3(x, -ButtonHeight / 2f, 0f);
                view.edges[i].transform.localScale = new Vector3(ButtonWidth, 0.03f, 1f);
                view.labels[i] = UiText.Create($"Label{i}", go.transform, names[i], 44, TextAnchor.MiddleCenter, Order + 2,
                    CardArt.TextSoft, FontRole.Mincho);
                view.labels[i].transform.localPosition = new Vector3(x, 0f, 0f);
            }
            go.SetActive(false);
            return view;
        }
    }
}
