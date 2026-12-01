using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Card-table art generated in code at runtime (FR-030): card face, card back, soft shadow,
    /// empty-slot outline, cursor outline, felt and a 1px line. No image assets are added.
    /// </summary>
    public static class CardArt
    {
        public const float PixelsPerUnit = 200f;

        public static readonly Color Ivory = new Color32(0xF4, 0xEE, 0xE0, 0xFF);
        public static readonly Color Ink = new Color32(0x1E, 0x1D, 0x22, 0xFF);
        public static readonly Color CardRed = new Color32(0xA9, 0x2A, 0x24, 0xFF);
        public static readonly Color Oxblood = new Color32(0x5E, 0x1C, 0x22, 0xFF);
        public static readonly Color Gold = new Color32(0xC8, 0xA4, 0x5D, 0xFF);
        public static readonly Color FeltCenter = new Color32(0x1F, 0x4A, 0x37, 0xFF);
        public static readonly Color FeltEdge = new Color32(0x08, 0x18, 0x12, 0xFF);
        /// <summary>Pokyun pre-notice red (002 FR-S02).</summary>
        public static readonly Color GlowRed = new Color32(0xFF, 0x26, 0x1E, 0xFF);
        public static readonly Color TextSoft = new Color32(0xE9, 0xE1, 0xCC, 0xFF);

        static Sprite face, back, shadow, slot, cursor, felt, pixel, panel, faceFrame, glow, chipFill, chipRim, halo;

        public static Sprite Face => face != null ? face : face = MakeFace(CardView.Width, CardView.Height);
        public static Sprite Back => back != null ? back : back = MakeBack(CardView.Width, CardView.Height);
        public static Sprite Shadow => shadow != null ? shadow : shadow = MakeShadow(CardView.Width, CardView.Height);
        public static Sprite Slot => slot != null ? slot : slot = MakeOutline(CardView.Width, CardView.Height, 0.06f, 3f);
        public static Sprite Cursor => cursor != null ? cursor : cursor = MakeOutline(CardView.Width + 0.12f, CardView.Height + 0.12f, 0.09f, 4f);
        public static Sprite Felt => felt != null ? felt : felt = MakeFelt();
        public static Sprite Pixel => pixel != null ? pixel : pixel = MakePixel();
        public static Sprite Panel => panel != null ? panel : panel = MakePanel(11.0f, 7.4f);
        /// <summary>Soft white halo hugging the card edge; tinted red for the Pokyun pre-notice (002 FR-S02).</summary>
        public static Sprite Glow => glow != null ? glow : glow = MakeGlow(CardView.Width, CardView.Height);
        /// <summary>Hold chip (003 FR-H11): white disc, tinted with the hold colour.</summary>
        public static Sprite ChipFill => chipFill != null ? chipFill : chipFill = MakeDisc(ChipRadius - 0.05f);
        /// <summary>Hold chip rim: ivory ring with a thin gold line (not tinted).</summary>
        public static Sprite ChipRim => chipRim != null ? chipRim : chipRim = MakeChipRim(ChipRadius);
        /// <summary>Soft round halo behind the hold chip; tinted.</summary>
        public static Sprite Halo => halo != null ? halo : halo = MakeHalo(ChipRadius * 2.6f);
        public const float ChipRadius = 0.4f;
        /// <summary>Thin frame around the centre of J, Q and K.</summary>
        public static Sprite FaceFrame => faceFrame != null ? faceFrame : faceFrame = MakeOutline(CardView.Width - 0.5f, CardView.Height - 0.56f, 0.05f, 3f);

        static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4,
            };
            return tex;
        }

        static Sprite ToSprite(Texture2D tex, Color32[] pixels)
        {
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        static int Px(float units) => Mathf.RoundToInt(units * PixelsPerUnit);

        static float Cover(int x, int y, int w, int h, float radius, float inset = 0f) =>
            ArtMath.RoundedRectCoverage(x + 0.5f - w / 2f, y + 0.5f - h / 2f, w - 2f * inset, h - 2f * inset, Mathf.Max(1f, radius - inset));

        static Color32 Blend(Color under, Color over, float a) => Color.Lerp(under, over, a);

        static Sprite MakeFace(float wu, float hu)
        {
            int w = Px(wu), h = Px(hu);
            float r = Px(0.07f);
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            var edge = new Color32(0xCF, 0xC5, 0xAE, 0xFF);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float outer = Cover(x, y, w, h, r);
                float inner = Cover(x, y, w, h, r, 2.5f);
                // paper: a touch lighter at the top
                var paper = Color.Lerp(Ivory, Color.white, 0.25f * y / h);
                var c = Color.Lerp(edge, paper, inner);
                c.a = outer;
                px[y * w + x] = c;
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeBack(float wu, float hu)
        {
            int w = Px(wu), h = Px(hu);
            float r = Px(0.07f);
            float inset = Px(0.055f);
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            var line = new Color(Ivory.r, Ivory.g, Ivory.b, 1f);
            const float spacing = 11f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float outer = Cover(x, y, w, h, r);
                Color c = Ivory;
                // ivory margin, then a thin gold frame, then the oxblood field with a fine lattice
                float field = Cover(x, y, w, h, r, inset);
                c = Color.Lerp(c, Gold, Cover(x, y, w, h, r, inset - 3f) - field);
                var oxblood = Oxblood;
                float d1 = Mathf.Abs(((x + y) % spacing) - spacing / 2f);
                float d2 = Mathf.Abs(((x - y + 1000f) % spacing) - spacing / 2f);
                float lattice = Mathf.Clamp01(1.2f - Mathf.Min(d1, d2)) * 0.22f;
                oxblood = Color.Lerp(oxblood, line, lattice);
                c = Color.Lerp(c, oxblood, field);
                c.a = outer;
                px[y * w + x] = c;
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeShadow(float wu, float hu)
        {
            const float blur = 18f;
            int w = Px(wu) + (int)(blur * 2), h = Px(hu) + (int)(blur * 2);
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - w / 2f) - (Px(wu) / 2f - 14f);
                float qy = Mathf.Abs(y + 0.5f - h / 2f) - (Px(hu) / 2f - 14f);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                          + Mathf.Min(Mathf.Max(qx, qy), 0f) - 14f;
                float a = Mathf.Clamp01(1f - (d + blur) / (2f * blur));
                px[y * w + x] = new Color(0f, 0f, 0f, a * a);
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeGlow(float wu, float hu)
        {
            const float spread = 56f; // halo width outside the card, in pixels
            const float inner = 14f;  // how far the glow reaches inside the edge
            const float radius = 14f;
            int w = Px(wu) + (int)(spread * 2), h = Px(hu) + (int)(spread * 2);
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - w / 2f) - (Px(wu) / 2f - radius);
                float qy = Mathf.Abs(y + 0.5f - h / 2f) - (Px(hu) / 2f - radius);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                          + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = d >= 0f ? Mathf.Pow(Mathf.Clamp01(1f - d / spread), 1.3f) : Mathf.Clamp01(1f + d / inner);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeDisc(float radiusUnits)
        {
            int size = Px(radiusUnits * 2f) + 4;
            float r = Px(radiusUnits);
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - size / 2f) * (x + 0.5f - size / 2f) + (y + 0.5f - size / 2f) * (y + 0.5f - size / 2f));
                // Slightly brighter towards the top-left, like a glazed bead.
                float hx = x - size * 0.35f, hy = y - size * 0.65f;
                float shade = 0.82f + 0.18f * Mathf.Clamp01(1f - (hx * hx + hy * hy) / (r * r));
                px[y * size + x] = new Color(shade, shade, shade, Mathf.Clamp01(r - d + 0.5f));
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeChipRim(float radiusUnits)
        {
            int size = Px(radiusUnits * 2f) + 4;
            float r = Px(radiusUnits);
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - size / 2f) * (x + 0.5f - size / 2f) + (y + 0.5f - size / 2f) * (y + 0.5f - size / 2f));
                float outer = Mathf.Clamp01(r - d + 0.5f);
                float inner = Mathf.Clamp01(r - 12f - d + 0.5f);             // ring 12px wide
                float line = Mathf.Clamp01(1.5f - Mathf.Abs(d - (r - 6f)));  // gold hairline in the middle of the ring
                var c = Color.Lerp(Ivory, Gold, line);
                c.a = outer - inner;
                px[y * size + x] = c;
            }
            return ToSprite(tex, px);
        }

        static Sprite MakeHalo(float radiusUnits)
        {
            const float scale = 0.5f; // soft and large: half resolution is enough
            int size = Mathf.RoundToInt(Px(radiusUnits * 2f) * scale);
            float r = size / 2f;
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeOutline(float wu, float hu, float radiusUnits, float thickness)
        {
            int w = Px(wu), h = Px(hu);
            float r = Px(radiusUnits);
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = Cover(x, y, w, h, r) - Cover(x, y, w, h, r, thickness);
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
            return ToSprite(tex, px);
        }

        static Sprite MakePanel(float wu, float hu)
        {
            const float scale = 0.25f; // panel is large: draw at a quarter resolution
            int w = Mathf.RoundToInt(Px(wu) * scale), h = Mathf.RoundToInt(Px(hu) * scale);
            float r = Px(0.12f) * scale;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float outer = Cover(x, y, w, h, r);
                float frameOuter = Cover(x, y, w, h, r, 9f);
                float frameInner = Cover(x, y, w, h, r, 10.5f);
                var c = Color.Lerp(Ivory, Gold, frameOuter - frameInner);
                c.a = outer;
                px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeFelt()
        {
            const int w = 640, h = 360;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            var rng = new System.Random(7);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f);
                float dy = (y - h / 2f) / (h / 2f);
                float vignette = Mathf.Clamp01(Mathf.Pow(dx * dx * 0.55f + dy * dy * 0.8f, 0.9f));
                var c = Color.Lerp(FeltCenter, FeltEdge, vignette);
                float grain = ((float)rng.NextDouble() - 0.5f) * 0.035f;
                c.r += grain; c.g += grain; c.b += grain;
                c.a = 1f;
                px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 30f, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakePixel()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
        }
    }
}
