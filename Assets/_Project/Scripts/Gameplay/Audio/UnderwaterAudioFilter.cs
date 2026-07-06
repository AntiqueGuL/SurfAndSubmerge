using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Audio
{
    /// <summary>
    /// The "ears underwater" treatment: while the bonus dive is active, sweeps a low-pass
    /// filter down over the listener so the whole mix goes muffled, and switches on an
    /// underwater reverb for the echoey interior. Lives on the AudioListener's GameObject and
    /// adds its own filter components at runtime, so no mixer or manual setup is required —
    /// it complements (and works without) the optional mixer snapshots on the
    /// <see cref="AmbienceController"/>.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class UnderwaterAudioFilter : MonoBehaviour
    {
        [Header("Muffle (low-pass)")]
        [Tooltip("Cutoff above ~20 kHz is inaudible — effectively no filtering at the surface.")]
        [SerializeField, Min(1000f)] private float _surfaceCutoff = 22000f;

        [Tooltip("Everything above this dies while diving; ~700 Hz reads as thick water.")]
        [SerializeField, Min(100f)] private float _underwaterCutoff = 700f;

        [Tooltip("Seconds for the full muffle sweep, matched to the camera's dive blend.")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.8f;

        [Header("Echo (reverb)")]
        [Tooltip("Underwater reverb engages once the dive is mostly done — the splash masks the switch.")]
        [SerializeField] private bool _useReverb = true;

        private AudioLowPassFilter _lowPass;
        private AudioReverbFilter _reverb;
        private IBonusMode _bonus;
        private float _blend; // 0 = surface, 1 = submerged, eased

        private void Awake()
        {
            _lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            _lowPass.cutoffFrequency = _surfaceCutoff;
            _lowPass.enabled = false;

            _reverb = gameObject.AddComponent<AudioReverbFilter>();
            _reverb.reverbPreset = AudioReverbPreset.Underwater;
            _reverb.enabled = false;
        }

        private void Start() => ServiceLocator.TryGet(out _bonus);

        private void Update()
        {
            bool diving = _bonus != null && _bonus.IsActive;
            float target = diving ? 1f : 0f;

            if (_blend == target && target == 0f)
                return; // settled at the surface — no per-frame filter work

            _blend = Mathf.MoveTowards(_blend, target, Time.unscaledDeltaTime / _fadeSeconds);

            // Sweep on a log curve — a linear Hz fade spends most of its time inaudibly
            // high and then cuts abruptly at the bottom.
            _lowPass.cutoffFrequency = Mathf.Exp(
                Mathf.Lerp(Mathf.Log(_surfaceCutoff), Mathf.Log(_underwaterCutoff), _blend));
            _lowPass.enabled = _blend > 0.001f;

            _reverb.enabled = _useReverb && _blend > 0.5f;
        }
    }
}
