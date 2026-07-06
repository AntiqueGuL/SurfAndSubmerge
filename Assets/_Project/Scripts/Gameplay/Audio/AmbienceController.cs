using UnityEngine;
using UnityEngine.Audio;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Audio;

namespace SurfAndSubmerge.Gameplay.Audio
{
    /// <summary>
    /// Performs the soundscape in real time from two <see cref="AmbienceProfile"/> beds: the
    /// surface bed (waves, wind, foam loops + gull/children/boat scatters) and an underwater
    /// bed (muffled sea, deep drone, bubbles + whale-call scatters). The beds crossfade as the
    /// player dives and surfaces, layers breathe on slow sine drifts so long loops never read
    /// as static, scatters fire at random intervals/pitch/pan, and wind swells both in rough
    /// weather and while the tsunami chases. Map themes can swap the surface profile via
    /// <see cref="OverrideProfile"/>. Pure audio; owns its sources and routes them to the
    /// given mixer group.
    /// </summary>
    public sealed class AmbienceController : MonoBehaviour
    {
        [SerializeField] private AmbienceProfile _profile;

        [Tooltip("Soundscape while diving (muffled sea, deep drone, bubbles, whale calls). Crossfades in as the surface bed ducks.")]
        [SerializeField] private AmbienceProfile _underwaterProfile;

        [Tooltip("Mixer group the whole ambience bed routes into (make an \"Ambience\" group).")]
        [SerializeField] private AudioMixerGroup _output;

        [Header("Underwater (bonus dive)")]
        [Tooltip("Surface-bed master volume while diving; the surface world sounds far away.")]
        [SerializeField, Range(0f, 1f)] private float _underwaterDuck = 0.2f;
        [SerializeField, Min(0.1f)] private float _duckFadeSpeed = 2f;
        [Tooltip("Optional snapshot pair for the dive (e.g. low-pass on the Ambience group). Leave empty to just duck.")]
        [SerializeField] private AudioMixerSnapshot _surfaceSnapshot;
        [SerializeField] private AudioMixerSnapshot _underwaterSnapshot;
        [SerializeField, Min(0f)] private float _snapshotBlend = 0.6f;

        [Header("Weather")]
        [Tooltip("Weather that counts as rough — boosts layers with RoughWeatherGain > 1.")]
        [SerializeField] private WeatherType[] _roughWeathers = { WeatherType.Rain, WeatherType.Storm };
        [SerializeField, Min(0.1f)] private float _weatherFadeSpeed = 0.5f;

        [Header("Scatter voices")]
        [Tooltip("Concurrent scatter sounds; 3–4 is plenty.")]
        [SerializeField, Range(1, 8)] private int _scatterVoices = 4;

        /// <summary>Runtime state for one profile's bed: its loop sources and scatter timers.</summary>
        private sealed class Bed
        {
            public AmbienceProfile Profile;
            public AudioSource[] LoopSources = System.Array.Empty<AudioSource>();
            public float[] LoopPhases = System.Array.Empty<float>();
            public float[] NextScatterTime = System.Array.Empty<float>();
        }

        private readonly Bed _surface = new();
        private readonly Bed _underwater = new();
        private AmbienceProfile _defaultProfile;
        private AudioSource[] _scatterSources;
        private int _nextVoice;
        private bool _built;

        private IBonusMode _bonus;
        private IWeatherSystem _weather;
        private ITsunamiEvent _tsunami;
        private float _dive;               // 0 = surface, 1 = fully submerged, eased
        private float _rough;              // 0 = calm, 1 = rough weather/tsunami, eased
        private bool _isDaytime = true;

        private void Awake() => _defaultProfile = _profile;

        /// <summary>Map themes swap the surface soundscape here; null restores the scene default.</summary>
        public void OverrideProfile(AmbienceProfile profile)
        {
            var target = profile != null ? profile : _defaultProfile;
            if (target == _profile)
                return;

            _profile = target;
            if (_built)
                RebuildBed(_surface, _profile);
        }

        private void Start()
        {
            BuildScatterVoices();
            RebuildBed(_surface, _profile);
            RebuildBed(_underwater, _underwaterProfile);
            _built = true;

            if (ServiceLocator.TryGet(out _bonus))
            {
                _bonus.OnStarted += OnDiveStarted;
                _bonus.OnEnded += OnDiveEnded;
            }

            if (ServiceLocator.TryGet(out _weather))
            {
                _weather.OnWeatherChanged += OnWeatherChanged;
                OnWeatherChanged(_weather.Current);
            }

            ServiceLocator.TryGet(out _tsunami);
        }

        private void OnDestroy()
        {
            if (_bonus != null)
            {
                _bonus.OnStarted -= OnDiveStarted;
                _bonus.OnEnded -= OnDiveEnded;
            }

            if (_weather != null)
                _weather.OnWeatherChanged -= OnWeatherChanged;
        }

        private void BuildScatterVoices()
        {
            _scatterSources = new AudioSource[_scatterVoices];
            for (int i = 0; i < _scatterVoices; i++)
                _scatterSources[i] = NewVoice($"Scatter_{i}");
        }

        private void RebuildBed(Bed bed, AmbienceProfile profile)
        {
            foreach (var source in bed.LoopSources)
                if (source != null)
                    Destroy(source.gameObject);

            bed.Profile = profile;

            var loops = profile != null ? profile.Loops : null;
            int loopCount = loops != null ? loops.Length : 0;
            bed.LoopSources = new AudioSource[loopCount];
            bed.LoopPhases = new float[loopCount];

            for (int i = 0; i < loopCount; i++)
            {
                var layer = loops[i];
                if (layer == null || layer.Clip == null)
                    continue;

                var source = NewVoice($"Loop_{layer.Label}");
                source.clip = layer.Clip;
                source.loop = true;
                source.volume = 0f; // Update fades it in from silence
                // Random start offset so two sessions never sound identical.
                source.time = Random.value * layer.Clip.length;
                source.Play();

                bed.LoopSources[i] = source;
                bed.LoopPhases[i] = Random.value * Mathf.PI * 2f;
            }

            ResetScatterTimers(bed);
        }

        private void ResetScatterTimers(Bed bed)
        {
            var scatters = bed.Profile != null ? bed.Profile.Scatters : null;
            int scatterCount = scatters != null ? scatters.Length : 0;
            bed.NextScatterTime = new float[scatterCount];
            for (int i = 0; i < scatterCount; i++)
                bed.NextScatterTime[i] = Time.unscaledTime + RandomInterval(scatters[i]) * Random.value;
        }

        private AudioSource NewVoice(string label)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.spatialBlend = 0f; // stereo bed; pan gives the width
            source.outputAudioMixerGroup = _output;
            return source;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;

            bool diving = _bonus != null && _bonus.IsActive;
            _dive = Mathf.MoveTowards(_dive, diving ? 1f : 0f, _duckFadeSpeed * dt);

            // The tsunami counts as rough too: the sea should rage while the wave chases.
            bool rough = IsRough(_weather != null ? _weather.Current : WeatherType.Day) ||
                         (_tsunami != null && _tsunami.IsActive);
            _rough = Mathf.MoveTowards(_rough, rough ? 1f : 0f, _weatherFadeSpeed * dt);

            float surfaceGain = Mathf.Lerp(1f, _underwaterDuck, _dive);
            UpdateLoops(_surface, time, surfaceGain);
            UpdateLoops(_underwater, time, _dive);

            UpdateScatters(_surface, time, surfaceGain, diving);
            if (diving)
                UpdateScatters(_underwater, time, _dive, diving);
        }

        private void UpdateLoops(Bed bed, float time, float gain)
        {
            var loops = bed.Profile != null ? bed.Profile.Loops : null;
            if (loops == null)
                return;

            for (int i = 0; i < bed.LoopSources.Length && i < loops.Length; i++)
            {
                var source = bed.LoopSources[i];
                var layer = loops[i];
                if (source == null || layer == null)
                    continue;

                // Fully faded-out beds pause instead of playing silence — a few sources less on mobile.
                if (gain <= 0.001f)
                {
                    if (source.isPlaying)
                        source.Pause();
                    continue;
                }
                if (!source.isPlaying)
                    source.UnPause();

                float breathe = 1f + Mathf.Sin(time * layer.BreatheSpeed * Mathf.PI * 2f + bed.LoopPhases[i]) * layer.Breathe;
                float weather = Mathf.Lerp(1f, layer.RoughWeatherGain, _rough);
                source.volume = Mathf.Clamp01(layer.Volume * breathe * weather) * gain;
            }
        }

        private void UpdateScatters(Bed bed, float time, float gain, bool diving)
        {
            var scatters = bed.Profile != null ? bed.Profile.Scatters : null;
            if (scatters == null)
                return;

            for (int i = 0; i < bed.NextScatterTime.Length && i < scatters.Length; i++)
            {
                if (time < bed.NextScatterTime[i])
                    continue;

                var scatter = scatters[i];
                bed.NextScatterTime[i] = time + RandomInterval(scatter);

                if (scatter == null || scatter.Clips == null || scatter.Clips.Length == 0)
                    continue;
                if (scatter.SurfaceOnly && diving)
                    continue;
                if (scatter.DaytimeOnly && !_isDaytime)
                    continue;

                var clip = scatter.Clips[Random.Range(0, scatter.Clips.Length)];
                if (clip == null)
                    continue;

                var voice = _scatterSources[_nextVoice];
                _nextVoice = (_nextVoice + 1) % _scatterSources.Length;

                voice.pitch = Random.Range(scatter.MinPitch, scatter.MaxPitch);
                voice.panStereo = Random.Range(-scatter.PanWidth, scatter.PanWidth);
                voice.PlayOneShot(clip, Random.Range(scatter.MinVolume, scatter.MaxVolume) * gain);
            }
        }

        private float RandomInterval(AmbienceProfile.ScatterSound scatter) =>
            scatter != null ? Random.Range(scatter.MinInterval, Mathf.Max(scatter.MinInterval, scatter.MaxInterval)) : 10f;

        private bool IsRough(WeatherType weather)
        {
            if (_roughWeathers != null)
                foreach (var rough in _roughWeathers)
                    if (rough == weather)
                        return true;
            return false;
        }

        private void OnWeatherChanged(WeatherType weather) =>
            _isDaytime = weather == WeatherType.Day || weather == WeatherType.Sunset;

        private void OnDiveStarted()
        {
            // Fresh timers so the whale doesn't greet every dive with a backlog of calls.
            ResetScatterTimers(_underwater);
            TransitionTo(_underwaterSnapshot);
        }

        private void OnDiveEnded() => TransitionTo(_surfaceSnapshot);

        private void TransitionTo(AudioMixerSnapshot snapshot)
        {
            if (snapshot != null)
                snapshot.TransitionTo(_snapshotBlend);
        }
    }
}
