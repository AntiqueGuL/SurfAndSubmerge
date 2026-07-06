using System;
using UnityEngine;
using UnityEngine.Rendering;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Weather;

namespace SurfAndSubmerge.Gameplay.Weather
{
    /// <summary>
    /// Drives weather from the score: watches <see cref="IScoreProvider"/>, picks the current
    /// stage from a <see cref="WeatherSchedule"/>, and smoothly blends the sun, ambient, fog and
    /// rain toward it. Registers as <see cref="IWeatherSystem"/> so others can react to changes.
    /// </summary>
    public sealed class WeatherSystem : MonoBehaviour, IWeatherSystem
    {
        [SerializeField] private WeatherSchedule _schedule;
        [SerializeField] private Light _sun;
        [SerializeField] private ParticleSystem _rain;

        [Tooltip("Rain particle emission (per second) at intensity 1.")]
        [SerializeField, Min(0f)] private float _maxRainRate = 600f;

        [Header("Underwater bonus")]
        [Tooltip("Fog/ambient/sun the dive blends toward — the underwater world's own weather, independent of the score-driven schedule.")]
        [SerializeField] private WeatherProfile _underwaterProfile;
        [Tooltip("Seconds to blend in/out, matched to the camera's dive/surface blend.")]
        [SerializeField, Min(0.05f)] private float _diveBlendSeconds = 1.2f;

        private IScoreProvider _score;
        private IBonusMode _bonus;
        private WeatherProfile _currentProfile;
        private WeatherSnapshot _underwaterSnapshot;
        private float _dive; // 0 = surface weather, 1 = fully submerged, eased

        private WeatherSnapshot _from, _to, _currentSnapshot;
        private float _blendTimer, _blendDuration;

        public WeatherType Current { get; private set; }
        public event Action<WeatherType> OnWeatherChanged;

        private void Awake()
        {
            // Weather owns these render settings, so make sure they respond.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            ServiceLocator.Register<IWeatherSystem>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IWeatherSystem>();
            if (_score != null)
                _score.OnScoreChanged -= OnScoreChanged;
        }

        private void Start()
        {
            int score = 0;
            if (ServiceLocator.TryGet(out _score))
            {
                _score.OnScoreChanged += OnScoreChanged;
                score = _score.Score;
            }

            ServiceLocator.TryGet(out _bonus);
            if (_underwaterProfile != null)
                _underwaterSnapshot = WeatherSnapshot.From(_underwaterProfile);

            ApplyImmediate(_schedule != null ? _schedule.StageFor(score) : null);
        }

        private void OnScoreChanged(int score)
        {
            if (_schedule == null)
                return;

            var profile = _schedule.StageFor(score);
            if (profile != null && profile != _currentProfile)
                BlendTo(profile);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_blendDuration > 0f && _blendTimer < _blendDuration)
            {
                _blendTimer = Mathf.Min(_blendDuration, _blendTimer + dt);
                _currentSnapshot = WeatherSnapshot.Lerp(_from, _to, _blendTimer / _blendDuration);
            }

            // The dive overrides the score-driven weather entirely — the underwater bonus is
            // its own little world, not another "weather" on top of whatever was showing.
            bool diving = _bonus != null && _bonus.IsActive;
            _dive = Mathf.MoveTowards(_dive, diving ? 1f : 0f, dt / _diveBlendSeconds);

            var rendered = _dive > 0.0001f && _underwaterProfile != null
                ? WeatherSnapshot.Lerp(_currentSnapshot, _underwaterSnapshot, _dive)
                : _currentSnapshot;
            ApplyToRender(rendered);
        }

        private void BlendTo(WeatherProfile profile)
        {
            _from = _currentSnapshot;
            _to = WeatherSnapshot.From(profile);
            _blendDuration = profile.BlendDuration > 0f ? profile.BlendDuration : 2f;
            _blendTimer = 0f;
            _currentProfile = profile;

            if (Current != profile.Type)
            {
                Current = profile.Type;
                OnWeatherChanged?.Invoke(profile.Type);
            }
        }

        private void ApplyImmediate(WeatherProfile profile)
        {
            if (profile == null)
                return;

            _currentProfile = profile;
            Current = profile.Type;

            var snapshot = WeatherSnapshot.From(profile);
            _currentSnapshot = snapshot;
            ApplyToRender(snapshot);
            _from = _to = snapshot;
            _blendDuration = 0f;
            _blendTimer = 0f;

            OnWeatherChanged?.Invoke(profile.Type);
        }

        private void ApplyToRender(in WeatherSnapshot s)
        {
            if (_sun != null)
            {
                _sun.color = s.SunColor;
                _sun.intensity = s.SunIntensity;
                _sun.transform.rotation = s.SunRotation;
            }

            RenderSettings.ambientLight = s.AmbientColor;
            RenderSettings.fog = s.FogDensity > 0.0001f;
            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogDensity = s.FogDensity;

            if (_rain != null)
            {
                var emission = _rain.emission;
                emission.rateOverTime = s.RainIntensity * _maxRainRate;
            }
        }
    }
}
