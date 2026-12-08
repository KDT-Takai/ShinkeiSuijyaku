namespace MemoryMatch.Core
{
    /// <summary>
    /// The right-side settings screen (005): four rows — the three flip-back speeds and the miss penalty.
    /// Moving only highlights; Space or a click confirms a speed or flips the penalty.
    /// </summary>
    public sealed class SettingsMenu
    {
        /// <summary>Row of the miss-penalty switch (after the three speeds).</summary>
        public const int PenaltyRow = 3;
        public const int RowCount = 4;

        public const FlipBackSpeed DefaultSpeed = FlipBackSpeed.Normal;

        static readonly float[] delays = { 0.5f, 1.0f, 1.8f };

        public SettingsMenu(FlipBackSpeed speed = DefaultSpeed, bool missPenalty = true)
        {
            Speed = Normalize((int)speed);
            MissPenalty = missPenalty;
            Selection = (int)Speed;
        }

        public bool IsOpen { get; private set; }

        /// <summary>Highlighted row, 0..3.</summary>
        public int Selection { get; private set; }

        /// <summary>Confirmed flip-back speed.</summary>
        public FlipBackSpeed Speed { get; private set; }

        /// <summary>Whether a miss costs points.</summary>
        public bool MissPenalty { get; private set; }

        /// <summary>Seconds a missed pair stays face up at the confirmed speed.</summary>
        public float FlipBackDelay => Delay(Speed);

        /// <summary>A saved speed number, or Normal when it is out of range.</summary>
        public static FlipBackSpeed Normalize(int index) =>
            index >= 0 && index < delays.Length ? (FlipBackSpeed)index : DefaultSpeed;

        public static float Delay(FlipBackSpeed speed) => delays[(int)Normalize((int)speed)];

        /// <summary>Opens at the confirmed speed's row, or closes.</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen) Selection = (int)Speed;
        }

        public void Move(int delta)
        {
            if (!IsOpen) return;
            int next = Selection + delta;
            Selection = next < 0 ? 0 : next > RowCount - 1 ? RowCount - 1 : next;
        }

        /// <summary>Confirms the highlighted row: a speed row sets the speed, the last row flips the penalty.</summary>
        public void Confirm()
        {
            if (!IsOpen) return;
            if (Selection == PenaltyRow) MissPenalty = !MissPenalty;
            else Speed = (FlipBackSpeed)Selection;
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
