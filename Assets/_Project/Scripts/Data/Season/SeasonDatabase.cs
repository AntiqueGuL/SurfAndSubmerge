using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Season
{
    /// <summary>
    /// The season calendar: an epoch date plus a fixed duration slices real time into season
    /// windows, and the ordered list cycles forever — season N uses definition N mod count.
    /// Add definitions over time to keep the rotation fresh.
    /// </summary>
    [CreateAssetMenu(fileName = "SeasonDatabase", menuName = "Surf & Submerge/Season Database")]
    public sealed class SeasonDatabase : ScriptableObject
    {
        [Header("Calendar")]
        [Tooltip("The date season 0 started.")]
        [Min(2020)] public int EpochYear = 2026;
        [Range(1, 12)] public int EpochMonth = 1;
        [Range(1, 31)] public int EpochDay = 1;

        [Min(1)] public int DurationDays = 30;

        [SerializeField] private SeasonDefinition[] _seasons;

        public IReadOnlyList<SeasonDefinition> Seasons => _seasons;

        public DateTime Epoch
        {
            get
            {
                try { return new DateTime(EpochYear, EpochMonth, EpochDay); }
                catch (ArgumentOutOfRangeException) { return new DateTime(2026, 1, 1); }
            }
        }

        public int IndexFor(DateTime now) =>
            Mathf.Max(0, (int)(now.Date - Epoch).TotalDays) / Mathf.Max(1, DurationDays);

        /// <summary>0-based day within the current season window.</summary>
        public int DayFor(DateTime now) =>
            Mathf.Max(0, (int)(now.Date - Epoch).TotalDays) % Mathf.Max(1, DurationDays);

        /// <summary>The definition for a season index — the list cycles. Null when empty.</summary>
        public SeasonDefinition SeasonAt(int index) =>
            _seasons != null && _seasons.Length > 0 && index >= 0
                ? _seasons[index % _seasons.Length]
                : null;
    }
}
