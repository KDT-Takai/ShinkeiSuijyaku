using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The hold icon above the board (003 FR-H11〜FR-H13, FR-H16): a glazed chip with an ivory rim and a gold
    /// hairline, a soft halo, and optionally the expectation as a number. Each colour step pops and flashes;
    /// gold glows harder and 激アツ pulses between red and gold. Original look; no machine-specific art.
    /// </summary>
    public sealed class HoryuView : MonoBehaviour
    {
        const float PopTime = 0.15f;
        const float AppearTime = 0.12f;
        const int Order = 8;

        static readonly Color White = new Color32(0xEE, 0xE9, 0xDA, 0xFF);
        static readonly Color Purple = new Color32(0x9B, 0x5C, 0xD9, 0xFF);
        static readonly Color Red = new Color32(0xD9, 0x2B, 0x22, 0xFF);
        static readonly Color Gold = new Color32(0xF2, 0xC2, 0x40, 0xFF);

        public Transform chip;
        public SpriteRenderer halo;
        public SpriteRenderer fill;
        public SpriteRenderer rim;
        public TextMesh expectation;

        void Awake()
        {
            halo.sprite = CardArt.Halo;
            fill.sprite = CardArt.ChipFill;
            rim.sprite = CardArt.ChipRim;
            Hide();
        }

        /// <summary>
        /// Draws the hold. <paramref name="sinceStart"/> is seconds since the hold appeared,
        /// <paramref name="sinceRise"/> seconds since the colour last went up (or since it appeared).
        /// </summary>
        public void Show(HoryuColor color, float sinceStart, float sinceRise, bool showExpectation)
        {
            gameObject.SetActive(true);
            float appear = Ease.OutCubic(sinceStart / AppearTime);
            float pop = sinceRise < PopTime && sinceStart > AppearTime ? 1f - sinceRise / PopTime : 0f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);

            Color tint = ColourOf(color, pulse);
            float glow = GlowOf(color, pulse) + 0.5f * pop;

            float s = appear * (1f + 0.35f * pop) * (color == HoryuColor.Gekiatsu ? 1.08f + 0.06f * pulse : 1f);
            chip.localScale = new Vector3(s, s, 1f);
            fill.color = Color.Lerp(tint, Color.white, 0.35f * pop);
            halo.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(glow) * appear);
            float h = 1f + 0.25f * pop + (color == HoryuColor.Gekiatsu ? 0.25f * pulse : 0f);
            halo.transform.localScale = new Vector3(h, h, 1f);

            expectation.gameObject.SetActive(showExpectation);
            if (showExpectation)
            {
                expectation.text = $"{CustomModes.Expectation(color)}%";
                expectation.color = color == HoryuColor.White ? CardArt.TextSoft : tint;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        static Color ColourOf(HoryuColor color, float pulse)
        {
            switch (color)
            {
                case HoryuColor.Purple: return Purple;
                case HoryuColor.Red: return Red;
                case HoryuColor.Gold: return Gold;
                case HoryuColor.Gekiatsu: return Color.Lerp(Red, Gold, pulse);
                default: return White;
            }
        }

        static float GlowOf(HoryuColor color, float pulse)
        {
            switch (color)
            {
                case HoryuColor.Purple: return 0.45f;
                case HoryuColor.Red: return 0.6f;
                case HoryuColor.Gold: return 0.85f;
                case HoryuColor.Gekiatsu: return 0.8f + 0.2f * pulse;
                default: return 0.18f;
            }
        }

        public static HoryuView Create()
        {
            var go = new GameObject("Horyu");
            go.transform.position = new Vector3(0f, 2.62f, 0f);
            var view = go.AddComponent<HoryuView>();
            view.chip = new GameObject("Chip").transform;
            view.chip.SetParent(go.transform, false);
            view.halo = UiText.Sprite("Halo", view.chip, null, Color.clear, Order);
            view.fill = UiText.Sprite("Fill", view.chip, null, Color.white, Order + 1);
            view.rim = UiText.Sprite("Rim", view.chip, null, Color.white, Order + 2);
            view.expectation = UiText.Create("Expectation", go.transform, "", 56, TextAnchor.MiddleLeft, Order + 3, CardArt.TextSoft, FontRole.Serif);
            view.expectation.transform.localPosition = new Vector3(CardArt.ChipRadius + 0.35f, 0f, 0f);
            go.SetActive(false);
            return view;
        }
    }
}
