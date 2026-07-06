using UnityEngine;
using SurfAndSubmerge.Data.Weather;

namespace SurfAndSubmerge.Gameplay.Weather
{
    /// <summary>
    /// Numeric snapshot of the rendered weather state. The system blends between two of these,
    /// so a weather change can be interrupted smoothly. Disabled fog is represented as density 0.
    /// </summary>
    public struct WeatherSnapshot
    {
        public Color SunColor;
        public float SunIntensity;
        public Quaternion SunRotation;
        public Color AmbientColor;
        public Color FogColor;
        public float FogDensity;
        public float RainIntensity;

        public static WeatherSnapshot From(WeatherProfile p) => new()
        {
            SunColor = p.SunColor,
            SunIntensity = p.SunIntensity,
            SunRotation = Quaternion.Euler(p.SunEuler),
            AmbientColor = p.AmbientColor,
            FogColor = p.FogColor,
            FogDensity = p.FogEnabled ? p.FogDensity : 0f,
            RainIntensity = p.RainIntensity
        };

        public static WeatherSnapshot Lerp(in WeatherSnapshot a, in WeatherSnapshot b, float t) => new()
        {
            SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
            SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
            SunRotation = Quaternion.Slerp(a.SunRotation, b.SunRotation, t),
            AmbientColor = Color.Lerp(a.AmbientColor, b.AmbientColor, t),
            FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
            FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
            RainIntensity = Mathf.Lerp(a.RainIntensity, b.RainIntensity, t)
        };
    }
}
