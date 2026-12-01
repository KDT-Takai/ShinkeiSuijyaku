using System.Collections.Generic;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Text helpers. Glyphs come from OS fonts loaded at runtime (no font assets in the project);
    /// the built-in LegacyRuntime font is the fallback (research R8).
    /// </summary>
    public static class UiText
    {
        static readonly Dictionary<FontRole, string[]> OsFonts = new Dictionary<FontRole, string[]>
        {
            { FontRole.Gothic, new[] { "Yu Gothic UI Semibold", "BIZ UDPGothic", "Meiryo UI", "Yu Gothic UI", "MS Gothic", "Arial" } },
            { FontRole.Mincho, new[] { "Yu Mincho Demibold", "BIZ UDPMincho Medium", "Yu Mincho", "MS Mincho", "Yu Gothic UI Semibold" } },
            { FontRole.Serif, new[] { "Georgia", "Times New Roman", "Yu Mincho" } },
        };

        static readonly Dictionary<FontRole, Font> cache = new Dictionary<FontRole, Font>();

        public static Font BuiltinFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Font FontFor(FontRole role)
        {
            if (!cache.TryGetValue(role, out var font) || font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(OsFonts[role], 128);
                if (font == null) font = BuiltinFont;
                cache[role] = font;
            }
            return font;
        }

        public static TextMesh Create(string name, Transform parent, string text, int fontSize, TextAnchor anchor,
            int sortingOrder, Color color, FontRole role = FontRole.Gothic)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            // Rasterise at twice the size and scale down by half: same on-screen size, sharper glyphs.
            mesh.fontSize = fontSize * 2;
            mesh.characterSize = 0.025f;
            mesh.anchor = anchor;
            mesh.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft || anchor == TextAnchor.LowerLeft
                ? TextAlignment.Left
                : anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight || anchor == TextAnchor.LowerRight
                    ? TextAlignment.Right
                    : TextAlignment.Center;
            mesh.color = color;
            go.AddComponent<TextStyle>().role = role;
            Apply(mesh, Application.isPlaying ? FontFor(role) : BuiltinFont);
            go.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return mesh;
        }

        public static void Apply(TextMesh mesh, Font font)
        {
            var renderer = mesh.GetComponent<MeshRenderer>();
            int order = renderer.sortingOrder;
            mesh.font = font;
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = order;
        }

        public static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = sortingOrder;
            return r;
        }
    }

    /// <summary>Small easing helpers for code-driven animation.</summary>
    public static class Ease
    {
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        /// <summary>0 → 1 → 0 over t in [0,1].</summary>
        public static float Bump(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
    }

    public static class Palette
    {
        // Muted seat colours that sit well on green felt.
        public static readonly Color[] Players =
        {
            new Color32(0x7F, 0xA7, 0xD6, 0xFF), // steel blue
            new Color32(0xD8, 0x7F, 0x6C, 0xFF), // terracotta
            new Color32(0x9C, 0xC2, 0x8E, 0xFF), // sage
            new Color32(0xD9, 0xB8, 0x6A, 0xFF), // ochre
        };
    }
}
