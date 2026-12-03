namespace Spin.Rhythm
{
    internal readonly struct SelectionInputFrame
    {
        public int Horizontal { get; }
        public int Vertical { get; }
        public int Direction => Horizontal != 0 ? Horizontal : -Vertical;
        public bool Confirmed { get; }
        public bool Cancelled { get; }
        public bool Started { get; }

        public SelectionInputFrame(int horizontal, int vertical, bool confirmed, bool cancelled, bool started)
        {
            Horizontal = horizontal;
            Vertical = vertical;
            Confirmed = confirmed;
            Cancelled = cancelled;
            Started = started;
        }
    }

    // Preserve short presses even when several Input System updates occur before a rendered frame.
    internal sealed class SelectionInputBuffer
    {
        private int heldHorizontal, heldVertical, pendingHorizontal, pendingVertical;
        private bool confirm, cancel, start;
        private double repeatAt;

        public void Navigate(int horizontal, int vertical, double time)
        {
            if (horizontal == heldHorizontal && vertical == heldVertical) return;
            heldHorizontal = horizontal;
            heldVertical = vertical;
            if (horizontal == 0 && vertical == 0) return;
            pendingHorizontal = horizontal;
            pendingVertical = vertical;
            repeatAt = time + .36;
        }

        public void Confirm() => confirm = true;
        public void Cancel() => cancel = true;
        public void Start() => start = true;

        public SelectionInputFrame Consume(double time)
        {
            int horizontal = pendingHorizontal, vertical = pendingVertical;
            pendingHorizontal = pendingVertical = 0;
            if (horizontal == 0 && vertical == 0 && (heldHorizontal != 0 || heldVertical != 0) && time >= repeatAt)
            {
                horizontal = heldHorizontal;
                vertical = heldVertical;
                repeatAt = time + .14;
            }
            var frame = new SelectionInputFrame(horizontal, vertical, confirm, cancel, start);
            confirm = cancel = start = false;
            return frame;
        }

        public void Reset()
        {
            heldHorizontal = heldVertical = pendingHorizontal = pendingVertical = 0;
            confirm = cancel = start = false;
            repeatAt = 0;
        }
    }
}
