using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Vfx
{
    /// <summary>
    /// Keeps the ambient eye-candy matched to where the player is, in real time: sun glitter
    /// sparkles on the water by day and sunset, neon lights and glowing plankton come out at
    /// night, bubbles/light shafts/a reef fish school appear during the underwater bonus, and a
    /// rainbow arcs over the horizon for a while when the rain clears. The whole rig rides along
    /// on the player's X/Z (the run is endless), and hidden features stop emitting first so
    /// their live particles die out instead of popping off.
    /// </summary>
    public sealed class EnvironmentVfxController : MonoBehaviour
    {
        [Header("Follow")]
        [Tooltip("The rig follows this on X/Z. Auto-found (the player) when empty.")]
        [SerializeField] private Transform _followTarget;

        [Header("Feature roots (children; instantiated by VfxSetup or hand-placed)")]
        [Tooltip("Güneş yansımaları — sparkles on the water. Day + Sunset.")]
        [SerializeField] private GameObject _sunGlitter;

        [Tooltip("Neon ışıklar — synthwave glow. Night only.")]
        [SerializeField] private GameObject _neon;

        [Tooltip("Parlayan planktonlar — drifting glow dots. Night, and always underwater.")]
        [SerializeField] private GameObject _plankton;

        [Tooltip("Baloncuklar — rising bubbles. Underwater bonus only.")]
        [SerializeField] private GameObject _bubbles;

        [Tooltip("Işık huzmeleri — god rays through the surface. Underwater bonus only.")]
        [SerializeField] private GameObject _lightShafts;

        [Tooltip("Balık sürüsü — a small reef shoal. Underwater bonus only.")]
        [SerializeField] private GameObject _fishSchool;

        [Tooltip("Balık parçacıkları — a camera-parented particle shoal drifting across the view. Underwater bonus only.")]
        [SerializeField] private GameObject _fishParticles;

        [Tooltip("Zemin kaustikleri — shimmering light-net on the seabed. Underwater bonus only.")]
        [SerializeField] private GameObject _caustics;

        [Tooltip("Gökkuşağı — the arc that follows the rain. Shown briefly when rain clears.")]
        [SerializeField] private GameObject _rainbow;

        [Header("Rainbow")]
        [Tooltip("Seconds the rainbow stays after rain/storm gives way to day or sunset.")]
        [SerializeField, Min(1f)] private float _rainbowSeconds = 14f;

        [Header("Transitions")]
        [Tooltip("Seconds a hidden root keeps simulating so its live particles finish instead of vanishing.")]
        [SerializeField, Min(0f)] private float _particleLinger = 2f;

        private struct PendingOff
        {
            public GameObject Root;
            public float At;
        }

        private readonly List<PendingOff> _pendingOff = new();
        private IWeatherSystem _weather;
        private IBonusMode _bonus;
        private WeatherType _lastWeather = WeatherType.Day;
        private float _rainbowUntil = -1f;
        private bool _rainbowVisible;

        private void Start()
        {
            if (_followTarget == null)
            {
                var player = FindFirstObjectByType<RunnerPlayerController>();
                if (player != null)
                    _followTarget = player.transform;
            }

            if (ServiceLocator.TryGet(out _weather))
            {
                _weather.OnWeatherChanged += OnWeatherChanged;
                _lastWeather = _weather.Current;
            }

            if (ServiceLocator.TryGet(out _bonus))
            {
                _bonus.OnStarted += Refresh;
                _bonus.OnEnded += Refresh;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (_weather != null)
                _weather.OnWeatherChanged -= OnWeatherChanged;

            if (_bonus != null)
            {
                _bonus.OnStarted -= Refresh;
                _bonus.OnEnded -= Refresh;
            }
        }

        private void OnWeatherChanged(WeatherType weather)
        {
            // The rainbow moment: rain or storm giving way to a clear sky.
            bool wasWet = _lastWeather == WeatherType.Rain || _lastWeather == WeatherType.Storm;
            bool nowClear = weather == WeatherType.Day || weather == WeatherType.Sunset;
            if (wasWet && nowClear)
                _rainbowUntil = Time.time + _rainbowSeconds;

            _lastWeather = weather;
            Refresh();
        }

        /// <summary>Recomputes every feature from the current weather + dive state.</summary>
        private void Refresh()
        {
            var weather = _weather != null ? _weather.Current : WeatherType.Day;
            bool diving = _bonus != null && _bonus.IsActive;
            bool clearSky = weather == WeatherType.Day || weather == WeatherType.Sunset;

            _rainbowVisible = !diving && clearSky && Time.time < _rainbowUntil;

            Show(_sunGlitter, !diving && clearSky);
            Show(_neon, !diving && weather == WeatherType.Night);
            Show(_plankton, diving || weather == WeatherType.Night);
            Show(_bubbles, diving);
            Show(_lightShafts, diving);
            Show(_fishSchool, diving);
            Show(_fishParticles, diving);
            Show(_caustics, diving);
            Show(_rainbow, _rainbowVisible);
        }

        private void Update()
        {
            // Retire the rainbow when its window closes (no event fires for a timer).
            if (_rainbowVisible && Time.time >= _rainbowUntil)
                Refresh();

            for (int i = _pendingOff.Count - 1; i >= 0; i--)
            {
                if (Time.time < _pendingOff[i].At)
                    continue;

                if (_pendingOff[i].Root != null)
                    _pendingOff[i].Root.SetActive(false);
                _pendingOff[i] = _pendingOff[^1];
                _pendingOff.RemoveAt(_pendingOff.Count - 1);
            }
        }

        private void LateUpdate()
        {
            if (_followTarget == null)
                return;

            // Ride along after the player has moved this frame; keep our own height.
            var p = transform.position;
            transform.position = new Vector3(_followTarget.position.x, p.y, _followTarget.position.z);
        }

        private void Show(GameObject root, bool visible)
        {
            if (root == null)
                return;

            if (visible)
            {
                CancelPendingOff(root);
                if (!root.activeSelf)
                    root.SetActive(true);

                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
                    if (!ps.isEmitting)
                        ps.Play();
                return;
            }

            if (!root.activeSelf || IsPendingOff(root))
                return;

            var systems = root.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in systems)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            // Particle features linger so live particles finish; plain objects can go now.
            float delay = systems.Length > 0 ? _particleLinger : 0f;
            _pendingOff.Add(new PendingOff { Root = root, At = Time.time + delay });
        }

        private bool IsPendingOff(GameObject root)
        {
            for (int i = 0; i < _pendingOff.Count; i++)
                if (_pendingOff[i].Root == root)
                    return true;
            return false;
        }

        private void CancelPendingOff(GameObject root)
        {
            for (int i = _pendingOff.Count - 1; i >= 0; i--)
            {
                if (_pendingOff[i].Root != root)
                    continue;

                _pendingOff[i] = _pendingOff[^1];
                _pendingOff.RemoveAt(_pendingOff.Count - 1);
            }
        }
    }
}
