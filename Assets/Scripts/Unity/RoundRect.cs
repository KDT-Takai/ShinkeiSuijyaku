using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>A 9-sliced rounded rectangle (filled or a hairline) that keeps round corners at any size.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RoundRect : MonoBehaviour
    {
        public bool outline;
        public Vector2 size = Vector2.one;
        SpriteRenderer sr;

        public SpriteRenderer Renderer => sr != null ? sr : sr = GetComponent<SpriteRenderer>();

        void Awake()
        {
            Renderer.sprite = outline ? CardArt.RoundLine : CardArt.RoundFill;
            Renderer.drawMode = SpriteDrawMode.Sliced;
            Renderer.size = size;
        }

        public Color Color
        {
            get => Renderer.color;
            set => Renderer.color = value;
        }

        public void SetSize(float width, float height)
        {
            size = new Vector2(width, height);
            if (Renderer.sprite != null) Renderer.size = size;
        }

        public void Place(float x, float y, float width, float height)
        {
            transform.localPosition = new Vector3(x, y, 0f);
            SetSize(width, height);
        }

        public static RoundRect Create(string name, Transform parent, Color color, int order, bool outline, float width = 1f, float height = 1f)
        {
            var r = UiText.Sprite(name, parent, null, color, order);
            var rr = r.gameObject.AddComponent<RoundRect>();
            rr.outline = outline;
            rr.size = new Vector2(width, height);
            r.drawMode = SpriteDrawMode.Sliced;
            return rr;
        }
    }
}
