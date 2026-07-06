using System;
using UnityEngine;

namespace SurfAndSubmerge.Data.Audio
{
    /// <summary>
    /// A beach soundscape recipe: continuous loop layers (waves, wind, foam) that gently
    /// "breathe" so they never read as static, plus scatter sounds (gulls, children, distant
    /// boats) fired at random intervals with random pitch/volume/pan. One asset per map or
    /// mood; the AmbienceController performs it.
    /// </summary>
    [CreateAssetMenu(fileName = "AmbienceProfile", menuName = "Surf & Submerge/Ambience Profile")]
    public sealed class AmbienceProfile : ScriptableObject
    {
        [Serializable]
        public sealed class LoopLayer
        {
            [Tooltip("Editor label, e.g. \"Waves\".")]
            public string Label;

            [Tooltip("Seamless loop clip.")]
            public AudioClip Clip;

            [Range(0f, 1f)] public float Volume = 0.8f;

            [Tooltip("How much the volume slowly drifts around its base (0 = static). Keeps long loops alive.")]
            [Range(0f, 1f)] public float Breathe = 0.15f;

            [Tooltip("Speed of that drift; ~0.1 = one swell every few seconds.")]
            [Min(0.01f)] public float BreatheSpeed = 0.12f;

            [Tooltip("Volume multiplier while the weather is rough (rain/storm). 1 = unaffected. Give wind ~2.")]
            [Min(0.1f)] public float RoughWeatherGain = 1f;
        }

        [Serializable]
        public sealed class ScatterSound
        {
            [Tooltip("Editor label, e.g. \"Gulls\".")]
            public string Label;

            [Tooltip("Random one of these plays each time; more takes = less repetition.")]
            public AudioClip[] Clips;

            [Tooltip("Seconds between plays, randomized in this range.")]
            [Min(1f)] public float MinInterval = 8f;
            [Min(1f)] public float MaxInterval = 25f;

            [Range(0f, 1f)] public float MinVolume = 0.5f;
            [Range(0f, 1f)] public float MaxVolume = 0.9f;

            [Tooltip("Random pitch keeps repeats from sounding identical.")]
            [Min(0.1f)] public float MinPitch = 0.92f;
            [Min(0.1f)] public float MaxPitch = 1.08f;

            [Tooltip("Random stereo spread; 1 = anywhere between full left and full right.")]
            [Range(0f, 1f)] public float PanWidth = 0.7f;

            [Tooltip("Muted during the underwater bonus (birds, children…).")]
            public bool SurfaceOnly = true;

            [Tooltip("Plays only in Day/Sunset weather — children shouldn't laugh at 3 AM in a storm.")]
            public bool DaytimeOnly;
        }

        public LoopLayer[] Loops;
        public ScatterSound[] Scatters;
    }
}
