namespace MemoryMatch.Core
{
    /// <summary>One suit mark on a card face. X is -1 (left), 0 or 1 (right); Y runs from 1 (top) to -1 (bottom).</summary>
    public readonly struct Pip
    {
        public readonly float X;
        public readonly float Y;

        /// <summary>Marks in the lower half are printed upside down, as on a real deck.</summary>
        public bool Flipped => Y < 0f;

        public Pip(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>Where the suit marks go on A–10, following the usual playing-card layout. J, Q and K have none.</summary>
    public static class PipLayout
    {
        const float Third = 1f / 3f;
        const float TwoThirds = 2f / 3f;

        static readonly Pip[][] Layouts =
        {
            null,
            new[] { C(0f) },                                                  // A
            new[] { C(1f), C(-1f) },                                          // 2
            new[] { C(1f), C(0f), C(-1f) },                                   // 3
            Sides(1f, -1f),                                                   // 4
            With(Sides(1f, -1f), C(0f)),                                      // 5
            Sides(1f, 0f, -1f),                                               // 6
            With(Sides(1f, 0f, -1f), C(0.5f)),                                // 7
            With(Sides(1f, 0f, -1f), C(0.5f), C(-0.5f)),                      // 8
            With(Sides(1f, Third, -Third, -1f), C(0f)),                       // 9
            With(Sides(1f, Third, -Third, -1f), C(TwoThirds), C(-TwoThirds)), // 10
        };

        static readonly Pip[] None = new Pip[0];

        public static Pip[] For(int rank) => rank >= 1 && rank <= 10 ? Layouts[rank] : None;

        static Pip C(float y) => new Pip(0f, y);

        static Pip[] Sides(params float[] ys)
        {
            var pips = new Pip[ys.Length * 2];
            for (int i = 0; i < ys.Length; i++)
            {
                pips[i * 2] = new Pip(-1f, ys[i]);
                pips[i * 2 + 1] = new Pip(1f, ys[i]);
            }
            return pips;
        }

        static Pip[] With(Pip[] pips, params Pip[] more)
        {
            var all = new Pip[pips.Length + more.Length];
            pips.CopyTo(all, 0);
            more.CopyTo(all, pips.Length);
            return all;
        }
    }
}
