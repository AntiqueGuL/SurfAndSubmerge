using System;

namespace SurfAndSubmerge.Systems.DailyWheel
{
    /// <summary>
    /// Persisted daily-wheel state. Times are UTC ticks rather than calendar-day strings so the
    /// cooldown is a precise rolling 24h window rather than a local-midnight reset.
    /// </summary>
    [Serializable]
    public sealed class WheelSaveData
    {
        public long lastSpinUtcTicks;

        /// <summary>Latest UTC time this service has ever observed — a clock-rollback guard.</summary>
        public long highWaterUtcTicks;

        public int streak;
    }
}
