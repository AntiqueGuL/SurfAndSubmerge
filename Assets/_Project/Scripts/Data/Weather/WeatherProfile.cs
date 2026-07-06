using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Weather
{
    /// <summary>
    /// The look of one weather state: directional light, ambient, fog and rain. The weather
    /// system blends between two of these, so every value is a lerp target.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherProfile", menuName = "Surf & Submerge/Weather Profile")]
    public sealed class WeatherProfile : ScriptableObject
    {
        public WeatherType Type;

        [Header("Sun (directional light)")]
        public Color SunColor = Color.white;
        [Min(0f)] public float SunIntensity = 1f;
        [Tooltip("Light rotation — low angles read as sunrise/sunset, high as midday.")]
        public Vector3 SunEuler = new(50f, -30f, 0f);

        [Header("Ambient")]
        public Color AmbientColor = new(0.5f, 0.5f, 0.5f);

        [Header("Fog")]
        public bool FogEnabled;
        public Color FogColor = Color.gray;
        [Min(0f)] public float FogDensity = 0.02f;

        [Header("Rain")]
        [Range(0f, 1f)] public float RainIntensity;

        [Header("Transition")]
        [Tooltip("Seconds to blend into this weather.")]
        [Min(0f)] public float BlendDuration = 2f;
    }
}
