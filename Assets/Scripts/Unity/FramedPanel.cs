using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// A felt panel with a double gold hairline and a suit mark in two corners (top left, and bottom right upside
    /// down, as on a card).
    /// </summary>
    public sealed class FramedPanel : MonoBehaviour
    {
        const float Inset = 0.11f;
        const float PipInset = 0.36f;

        public RoundRect fill;
        public RoundRect outer;
        public RoundRect inner;
        public TextMesh pipTop;
        public TextMesh pipBottom;

        public void Layout(float width, float height)
        {
            fill.SetSize(width, height);
            outer.SetSize(width, height);
            inner.SetSize(width - Inset * 2f, height - Inset * 2f);
            pipTop.transform.localPosition = new Vector3(-width / 2f + PipInset, height / 2f - PipInset, 0f);
            pipBottom.transform.localPosition = new Vector3(width / 2f - PipInset, -height / 2f + PipInset, 0f);
        }

        /// <summary>Frame brightness: 1 for the chosen panel, lower for the rest.</summary>
        public void SetGlow(float glow)
        {
            outer.Color = Deco.WithAlpha(CardArt.Gold, Mathf.Lerp(0.35f, 1f, glow));
            inner.Color = Deco.WithAlpha(CardArt.Gold, Mathf.Lerp(0.14f, 0.5f, glow));
            var pip = Deco.WithAlpha(pipTop.color, Mathf.Lerp(0.45f, 1f, glow));
            pipTop.color = pipBottom.color = pip;
        }

        public void SetSuit(string glyph, bool red)
        {
            pipTop.text = pipBottom.text = glyph;
            var c = red ? new Color(0.78f, 0.33f, 0.28f, 1f) : CardArt.Gold;
            pipTop.color = pipBottom.color = c;
        }

        public static FramedPanel Create(string name, Transform parent, int order, string suit = "♠", bool red = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<FramedPanel>();
            p.fill = RoundRect.Create("Fill", go.transform, Deco.PanelFelt, order, false);
            p.outer = RoundRect.Create("Outer", go.transform, CardArt.Gold, order + 1, true);
            p.inner = RoundRect.Create("Inner", go.transform, Deco.GoldDim, order + 1, true);
            p.pipTop = UiText.Create("PipTop", go.transform, suit, 60, TextAnchor.MiddleCenter, order + 1, CardArt.Gold);
            p.pipBottom = UiText.Create("PipBottom", go.transform, suit, 60, TextAnchor.MiddleCenter, order + 1, CardArt.Gold);
            p.pipBottom.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            p.SetSuit(suit, red);
            p.SetGlow(1f);
            return p;
        }
    }
}
