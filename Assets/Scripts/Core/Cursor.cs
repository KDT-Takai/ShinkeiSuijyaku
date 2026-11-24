namespace MemoryMatch.Core
{
    /// <summary>Board cursor. Clamped at the edges, never wraps (FR-005).</summary>
    public sealed class Cursor
    {
        public int Index { get; private set; }

        public int Column => Index % Board.Columns;
        public int Row => Index / Board.Columns;

        public void Move(int dx, int dy)
        {
            int column = Clamp(Column + dx, Board.Columns);
            int row = Clamp(Row + dy, Board.Rows);
            Index = row * Board.Columns + column;
        }

        /// <summary>Jumps to a card (mouse click). Out-of-range indexes are ignored.</summary>
        public void MoveTo(int index)
        {
            if (index >= 0 && index < Board.CardCount) Index = index;
        }

        public void Reset()
        {
            Index = 0;
        }

        static int Clamp(int value, int size) => value < 0 ? 0 : value >= size ? size - 1 : value;
    }
}
