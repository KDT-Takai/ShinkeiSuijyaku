using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The shared look of every menu, taken from the cards: felt panels with a double gold hairline like a card
    /// border and suit marks in the corners like card indices, and the chosen item as an ivory chip, like a card
    /// turned face up.
    /// </summary>
    public static class Deco
    {
        public static readonly Color PanelFelt = new Color(0.05f, 0.13f, 0.10f, 0.94f);
        public static readonly Color GoldDim = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.3f);
        public static readonly Color GoldFaint = new Color(CardArt.Gold.r, CardArt.Gold.g, CardArt.Gold.b, 0.18f);
        public static readonly Color SoftDim = new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.62f);
        /// <summary>Text on an ivory chip.</summary>
        public static Color OnChip => CardArt.Ink;

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
