namespace MemoryMatch.Core
{
    /// <summary>
    /// The right-side settings screen (002 FR-S09〜FR-S11, 003 FR-H15〜FR-H18): six rows — the five custom modes
    /// and the expectation display. Moving only highlights; Space or a click confirms a mode or flips the display.
    /// </summary>
    public sealed class SettingsMenu
    {
        /// <summary>Row of the expectation display (after the five modes).</summary>
        public const int ExpectationRow = 5;
        public const int RowCount = 6;

        public SettingsMenu(CustomMode mode, bool showExpectation = false)
        {
            Mode = CustomModes.Normalize((int)mode);
            ShowExpectation = showExpectation;
            Selection = (int)Mode;
        }

        public bool IsOpen { get; private set; }

        /// <summary>Highlighted row, 0..5.</summary>
        public int Selection { get; private set; }

        /// <summary>Confirmed custom mode.</summary>
        public CustomMode Mode { get; private set; }

        /// <summary>Whether the hold shows its expectation as a number.</summary>
        public bool ShowExpectation { get; private set; }

        /// <summary>Opens at the confirmed mode's row, or closes.</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen) Selection = (int)Mode;
        }

        public void Move(int delta)
        {
            if (!IsOpen) return;
            int next = Selection + delta;
            Selection = next < 0 ? 0 : next > RowCount - 1 ? RowCount - 1 : next;
        }

        /// <summary>Confirms the highlighted row: a mode row sets the mode, the last row flips the display.</summary>
        public void Confirm()
        {
            if (!IsOpen) return;
            if (Selection == ExpectationRow) ShowExpectation = !ShowExpectation;
            else Mode = CustomModes.All[Selection];
        }

        /// <summary>Click on a row: highlight and confirm it. Out-of-range rows are ignored.</summary>
        public void SelectAt(int row)
        {
            if (!IsOpen || row < 0 || row >= RowCount) return;
            Selection = row;
            Confirm();
        }
    }
}
