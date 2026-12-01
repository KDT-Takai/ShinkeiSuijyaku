using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Puchun (002 FR-S02): like a slot machine's "puchun", the picture switches off like an old CRT —
    /// it squeezes from top and bottom into a bright horizontal line, the line shrinks into a dot at the
    /// centre, the dot fades, the screen stays black, then the table fades back just before the card turns.
    /// Sits above the board and seats, below the result card.
    /// </summary>
    public sealed class SakibareView : MonoBehaviour
    {
        const int Order = 150;

        // Timeline (seconds), total Sakibare.PuchunDuration (1.0 s).
        const float SqueezeEnd = 0.14f;   // top and bottom close into a line
        const float ShrinkEnd = 0.27f;    // the line shrinks into a dot
        const float DotEnd = 0.40f;       // the dot fades
        const float FadeBack = 0.15f;     // last part: black fades away

        const float LineHalf = 0.035f;    // half height of the bright line

        public SpriteRenderer top;
        public SpriteRenderer bottom;
        public SpriteRenderer left;
        public SpriteRenderer right;
        public SpriteRenderer glare;      // the squeezed picture brightening
        public SpriteRenderer line;
        public SpriteRenderer dot;

        void Awake()
        {
            foreach (var r in new[] { top, bottom, left, right, glare, line }) r.sprite = CardArt.Pixel;
            dot.sprite = CardArt.Halo;
            Hide();
        }

        /// <summary><paramref name="elapsed"/> is seconds since the Puchun started.</summary>
        public void ShowPuchun(float elapsed)
        {
            var cam = Camera.main;
            float halfH = (cam != null ? cam.orthographicSize : 6f) + 0.5f;
            float halfW = (cam != null ? cam.orthographicSize * cam.aspect : 10.7f) + 0.5f;
            transform.position = cam != null ? new Vector3(cam.transform.position.x, cam.transform.position.y, -2f) : new Vector3(0f, 0f, -2f);

            float duration = Sakibare.PuchunDuration;
            float black = elapsed < duration - FadeBack ? 1f : Mathf.Clamp01((duration - elapsed) / FadeBack);

            // Vertical squeeze: the open gap goes from the full height to the line.
            float squeeze = Ease.InOutCubic(elapsed / SqueezeEnd);
            float gap = Mathf.Lerp(halfH, LineHalf, squeeze);
            // Horizontal shrink: the line goes from the full width to nothing.
            float shrink = Ease.InOutCubic((elapsed - SqueezeEnd) / (ShrinkEnd - SqueezeEnd));
            float half = Mathf.Lerp(halfW, 0f, shrink);

            SetBand(top, 0f, (gap + halfH) / 2f, halfW * 2f, halfH - gap, black);
            SetBand(bottom, 0f, -(gap + halfH) / 2f, halfW * 2f, halfH - gap, black);
            SetBand(left, -(half + halfW) / 2f, 0f, halfW - half, gap * 2f + 0.02f, black);
            SetBand(right, (half + halfW) / 2f, 0f, halfW - half, gap * 2f + 0.02f, black);

            // The squeezed picture glows brighter as it becomes a line.
            bool squeezing = elapsed < SqueezeEnd;
            SetBand(glare, 0f, 0f, half * 2f, gap * 2f, squeezing ? 0.85f * squeeze : 0f);
            float lineAlpha = elapsed < SqueezeEnd ? squeeze : elapsed < ShrinkEnd ? 1f : 0f;
            SetBand(line, 0f, 0f, half * 2f, LineHalf * 2f, lineAlpha);

            // A small bright dot that fades out after the line is gone.
            float dotAlpha = elapsed < SqueezeEnd ? 0f
                : elapsed < ShrinkEnd ? shrink
                : Mathf.Clamp01(1f - (elapsed - ShrinkEnd) / (DotEnd - ShrinkEnd));
            float dotSize = Mathf.Lerp(0.5f, 0.15f, Mathf.Clamp01((elapsed - ShrinkEnd) / (DotEnd - ShrinkEnd)));
            dot.enabled = dotAlpha > 0f;
            dot.color = new Color(1f, 1f, 1f, dotAlpha);
            dot.transform.localPosition = Vector3.zero;
            dot.transform.localScale = new Vector3(dotSize, dotSize, 1f);
        }

        static void SetBand(SpriteRenderer r, float x, float y, float width, float height, float alpha)
        {
            r.enabled = alpha > 0f && width > 0.0001f && height > 0.0001f;
            r.transform.localPosition = new Vector3(x, y, 0f);
            r.transform.localScale = new Vector3(Mathf.Max(width, 0f), Mathf.Max(height, 0f), 1f);
            var c = r.color;
            c.a = alpha;
            r.color = c;
        }

        public void Hide()
        {
            foreach (var r in new[] { top, bottom, left, right, glare, line, dot }) r.enabled = false;
        }

        public static SakibareView Create()
        {
            var go = new GameObject("Sakibare");
            go.transform.position = new Vector3(0f, 0f, -2f);
            var view = go.AddComponent<SakibareView>();
            view.top = UiText.Sprite("Top", go.transform, null, Color.black, Order);
            view.bottom = UiText.Sprite("Bottom", go.transform, null, Color.black, Order);
            view.left = UiText.Sprite("Left", go.transform, null, Color.black, Order);
            view.right = UiText.Sprite("Right", go.transform, null, Color.black, Order);
            view.glare = UiText.Sprite("Glare", go.transform, null, new Color(1f, 1f, 1f, 0f), Order + 1);
            view.line = UiText.Sprite("Line", go.transform, null, new Color(1f, 0.98f, 0.92f, 0f), Order + 2);
            view.dot = UiText.Sprite("Dot", go.transform, null, new Color(1f, 1f, 1f, 0f), Order + 3);
            return view;
        }
    }
}
