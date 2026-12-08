using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The "メニュー" button in the bottom-right corner while playing: the mouse counterpart of Esc, which opens the
    /// pause menu. Follows the screen corner, lights up under the mouse and answers whether a world point hits it.
    /// </summary>
    public sealed class MenuButtonView : MonoBehaviour
    {
        const float Width = 2.1f;
        const float Height = 0.62f;
        const float Margin = 0.25f;
        const int Order = 110;

        public SpriteRenderer plate;
        public SpriteRenderer edge;
        public TextMesh label;

        static readonly Color Felt = new Color(0.07f, 0.17f, 0.13f, 0.92f);

        void Awake()
        {
            plate.sprite = CardArt.Pixel;
            edge.sprite = CardArt.Pixel;
        }

        /// <summary>Shows or hides the button; <paramref name="hover"/> lights it up.</summary>
        public void Show(bool visible, bool hover)
        {
            gameObject.SetActive(visible);
            if (!visible) return;
            Place();
            plate.color = hover ? new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.3f) : Felt;
            label.color = hover ? (Color)CardArt.Gold : CardArt.TextSoft;
        }

        void Place()
        {
            // Follow the bottom-right corner: the Game view can be any shape and can be resized.
            var cam = Camera.main;
            if (cam == null) return;
            float x = cam.transform.position.x + cam.orthographicSize * cam.aspect - Width / 2f - Margin;
            float y = cam.transform.position.y - cam.orthographicSize + Height / 2f + Margin;
            transform.position = new Vector3(x, y, -1f);
        }

        /// <summary>Whether a world point is on the button (only while it shows).</summary>
        public bool Hit(Vector2 world)
        {
            if (!gameObject.activeSelf) return false;
            var local = world - (Vector2)transform.position;
            return Mathf.Abs(local.x) <= Width / 2f && Mathf.Abs(local.y) <= Height / 2f;
        }

        public static MenuButtonView Create()
        {
            var go = new GameObject("MenuButton");
            var view = go.AddComponent<MenuButtonView>();
            view.plate = UiText.Sprite("Plate", go.transform, null, Felt, Order);
            view.plate.transform.localScale = new Vector3(Width, Height, 1f);
            view.edge = UiText.Sprite("Edge", go.transform, null, CardArt.Gold, Order + 1);
            view.edge.transform.localPosition = new Vector3(0f, -Height / 2f, 0f);
            view.edge.transform.localScale = new Vector3(Width, 0.03f, 1f);
            view.label = UiText.Create("Label", go.transform, "≡　メニュー", 40, TextAnchor.MiddleCenter, Order + 2, CardArt.TextSoft);
            return view;
        }
    }
}
