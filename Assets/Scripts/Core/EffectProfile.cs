using System;
using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>
    /// How often the pre-notice and the hold effect fire, and how the hold's final colour is chosen
    /// (003 FR-H15). Colour tables are per mille (sum 1000) in <see cref="HoryuColor"/> order.
    /// </summary>
    public sealed class EffectProfile
    {
        public EffectProfile(int sakibareRate, int horyuHitRate, int horyuMissRate, IReadOnlyList<int> hitColors, IReadOnlyList<int> missColors)
        {
            SakibareRate = sakibareRate;
            HoryuHitRate = horyuHitRate;
            HoryuMissRate = horyuMissRate;
            HitColors = hitColors;
            MissColors = missColors;
        }

        /// <summary>Pre-notice rate (%) for a matching second card; a miss fires at a fifth (002 FR-S04).</summary>
        public int SakibareRate { get; }
        /// <summary>Hold rate (%) for a matching second card.</summary>
        public int HoryuHitRate { get; }
        /// <summary>Hold rate (%) for a missing second card.</summary>
        public int HoryuMissRate { get; }
        public IReadOnlyList<int> HitColors { get; }
        public IReadOnlyList<int> MissColors { get; }

        /// <summary>No pre-notice and no hold: the 001 game.</summary>
        public static EffectProfile Off { get; } =
            new EffectProfile(0, 0, 0, CustomModes.StandardHitColors, CustomModes.StandardMissColors);
    }

    /// <summary>The "custom" effect tendencies and their profiles (003 FR-H05, FR-H15).</summary>
    public static class CustomModes
    {
        public static readonly int[] StandardHitColors = { 50, 200, 300, 300, 150 };
        public static readonly int[] StandardMissColors = { 450, 350, 150, 48, 2 };
        public static readonly int[] MerihariHitColors = { 50, 100, 250, 400, 200 };
        public static readonly int[] MerihariMissColors = { 600, 300, 80, 20, 0 };

        static readonly CustomMode[] all =
            { CustomMode.Off, CustomMode.Normal, CustomMode.SakibareMode, CustomMode.SakiyomiChance, CustomMode.Merihari };

        static readonly int[] expectations = { 5, 20, 50, 80, 98 };

        static readonly EffectProfile normal = new EffectProfile(25, 40, 8, StandardHitColors, StandardMissColors);
        static readonly EffectProfile sakibare = new EffectProfile(50, 40, 8, StandardHitColors, StandardMissColors);
        static readonly EffectProfile sakiyomi = new EffectProfile(25, 30, 3, StandardHitColors, StandardMissColors);
        static readonly EffectProfile merihari = new EffectProfile(10, 30, 5, MerihariHitColors, MerihariMissColors);

        /// <summary>All modes in settings-screen order.</summary>
        public static IReadOnlyList<CustomMode> All => all;

        public const CustomMode Default = CustomMode.Normal;

        /// <summary>A saved mode number, or Normal when it is out of range.</summary>
        public static CustomMode Normalize(int index) =>
            index >= 0 && index < all.Length ? all[index] : Default;

        public static EffectProfile Profile(CustomMode mode)
        {
            switch (mode)
            {
                case CustomMode.Off: return EffectProfile.Off;
                case CustomMode.Normal: return normal;
                case CustomMode.SakibareMode: return sakibare;
                case CustomMode.SakiyomiChance: return sakiyomi;
                case CustomMode.Merihari: return merihari;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        /// <summary>Expectation shown next to a hold of this colour (%; a display guide, not a guarantee).</summary>
        public static int Expectation(HoryuColor color) => expectations[(int)color];
    }
}
