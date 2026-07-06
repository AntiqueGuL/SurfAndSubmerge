using System;
using UnityEngine;

namespace SurfAndSubmerge.Data.Weather
{
    /// <summary>
    /// Maps score thresholds to weather profiles. As the score climbs, the highest stage whose
    /// threshold has been reached becomes active — this is what makes weather "score-based".
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherSchedule", menuName = "Surf & Submerge/Weather Schedule")]
    public sealed class WeatherSchedule : ScriptableObject
    {
        [Serializable]
        public struct Stage
        {
            [Min(0)] public int ScoreThreshold;
            public WeatherProfile Profile;
        }

        [Tooltip("Author in ascending score order (evaluation is order-independent).")]
        [SerializeField] private Stage[] _stages;

        /// <summary>The profile for the highest threshold at or below <paramref name="score"/>.</summary>
        public WeatherProfile StageFor(int score)
        {
            WeatherProfile chosen = null;
            int best = int.MinValue;

            if (_stages != null)
            {
                foreach (var stage in _stages)
                {
                    if (stage.Profile != null && score >= stage.ScoreThreshold && stage.ScoreThreshold >= best)
                    {
                        best = stage.ScoreThreshold;
                        chosen = stage.Profile;
                    }
                }
            }

            return chosen;
        }
    }
}
