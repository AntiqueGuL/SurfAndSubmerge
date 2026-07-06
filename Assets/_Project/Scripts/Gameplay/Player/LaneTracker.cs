namespace SurfAndSubmerge.Gameplay.Player
{
    /// <summary>
    /// Tracks the active lane (0 = left, 1 = center, 2 = right) and resolves its world-X.
    /// Pure logic — no engine dependency — so it is trivially unit-testable.
    /// </summary>
    public sealed class LaneTracker
    {
        public const int LaneCount = 3;
        private const int CenterLane = 1;

        private readonly float _laneDistance;

        public int CurrentLane { get; private set; }

        /// <summary>World-space X of the current lane, centered on the middle lane.</summary>
        public float TargetX => (CurrentLane - CenterLane) * _laneDistance;

        public LaneTracker(float laneDistance, int startLane = CenterLane)
        {
            _laneDistance = laneDistance;
            CurrentLane = Clamp(startLane);
        }

        /// <returns>True if a move happened; false if already at the leftmost lane.</returns>
        public bool MoveLeft()
        {
            if (CurrentLane <= 0)
                return false;

            CurrentLane--;
            return true;
        }

        /// <returns>True if a move happened; false if already at the rightmost lane.</returns>
        public bool MoveRight()
        {
            if (CurrentLane >= LaneCount - 1)
                return false;

            CurrentLane++;
            return true;
        }

        private static int Clamp(int lane) => lane < 0 ? 0 : (lane > LaneCount - 1 ? LaneCount - 1 : lane);
    }
}
