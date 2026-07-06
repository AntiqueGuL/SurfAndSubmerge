using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Vfx;
using SurfAndSubmerge.Gameplay.Obstacles;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Vfx
{
    /// <summary>
    /// The one place gameplay turns into one-shot visuals: subscribes to run and meta events
    /// (jumps, landings, lane changes, crashes, dives, achievements, the daily wheel) and
    /// plays the matching <see cref="VfxLibrary"/> prefab through the pool manager — splashes
    /// land at water level under the player, fireworks burst in the sky ahead. Instances
    /// return to the pool after their entry's lifetime; nothing is instantiated mid-run.
    /// Player-rig references are found automatically when left empty.
    /// </summary>
    public sealed class GameplayVfx : MonoBehaviour
    {
        [SerializeField] private VfxLibrary _library;

        [Header("Player rig (auto-found when empty)")]
        [SerializeField] private RunnerPlayerController _player;
        [SerializeField] private PlayerObstacleSensor _obstacleSensor;

        [Header("Placement")]
        [Tooltip("World height of the water surface — splashes always sit on it.")]
        [SerializeField] private float _waterY;

        [Tooltip("Fireworks burst here relative to the player, plus a random sideways spread.")]
        [SerializeField] private Vector3 _fireworksOffset = new(0f, 12f, 30f);
        [SerializeField, Min(0f)] private float _fireworksSpread = 8f;

        [Header("Timing")]
        [Tooltip("Airborne at least this long before touching down counts as a landing splash.")]
        [SerializeField, Min(0f)] private float _minAirTimeForLandSplash = 0.2f;

        [Tooltip("Seconds after the whirlpool before the dive splash lands (matched to the sound).")]
        [SerializeField, Min(0f)] private float _diveDelay = 0.8f;

        private struct Live
        {
            public GameObject Instance;
            public float ReleaseAt;
        }

        private readonly List<Live> _live = new();
        private IPoolManager _pool;
        private IBonusMode _bonus;
        private IDailyWheel _wheel;
        private IAchievementService _achievements;

        private bool _wasGrounded = true;
        private float _airTime;
        private float _pendingDiveAt = -1f;

        private void Start()
        {
            ServiceLocator.TryGet(out _pool);

            // A couple of warm instances per event keeps the first splash hitch-free.
            if (_pool != null && _library != null && _library.Entries != null)
                foreach (var entry in _library.Entries)
                    if (entry != null && entry.Prefab != null)
                        _pool.Prewarm(entry.Prefab, 2);

            if (_player == null)
                _player = FindFirstObjectByType<RunnerPlayerController>();
            if (_obstacleSensor == null)
                _obstacleSensor = FindFirstObjectByType<PlayerObstacleSensor>();

            if (_player != null)
            {
                _player.OnJumped += OnJumped;
                _player.OnLaneChanged += OnLaneChanged;
            }

            if (_obstacleSensor != null)
                _obstacleSensor.OnObstacleHit += OnObstacleHit;

            if (ServiceLocator.TryGet(out _bonus))
            {
                _bonus.OnStarted += OnBonusStarted;
                _bonus.OnEnded += OnBonusEnded;
            }
            if (ServiceLocator.TryGet(out _wheel))
                _wheel.OnSpun += OnWheelSpun;
            if (ServiceLocator.TryGet(out _achievements))
                _achievements.OnUnlocked += OnAchievementUnlocked;
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.OnJumped -= OnJumped;
                _player.OnLaneChanged -= OnLaneChanged;
            }

            if (_obstacleSensor != null)
                _obstacleSensor.OnObstacleHit -= OnObstacleHit;

            if (_bonus != null)
            {
                _bonus.OnStarted -= OnBonusStarted;
                _bonus.OnEnded -= OnBonusEnded;
            }
            if (_wheel != null)
                _wheel.OnSpun -= OnWheelSpun;
            if (_achievements != null)
                _achievements.OnUnlocked -= OnAchievementUnlocked;
        }

        private void Update()
        {
            ReleaseFinished();
            DetectLanding();

            if (_pendingDiveAt >= 0f && Time.time >= _pendingDiveAt)
            {
                _pendingDiveAt = -1f;
                Play(VfxEvent.SplashBig, SplashPosition());
            }
        }

        /// <summary>Return pooled instances whose show is over (reverse remove-swap, no GC).</summary>
        private void ReleaseFinished()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                if (Time.time < _live[i].ReleaseAt)
                    continue;

                _pool?.Release(_live[i].Instance);
                _live[i] = _live[^1];
                _live.RemoveAt(_live.Count - 1);
            }
        }

        /// <summary>A real landing (not the grounded jitter of surfing) throws a big splash.</summary>
        private void DetectLanding()
        {
            if (_player == null)
                return;

            bool grounded = _player.IsGrounded;
            if (!grounded)
            {
                _airTime += Time.deltaTime;
            }
            else
            {
                if (!_wasGrounded && _airTime >= _minAirTimeForLandSplash)
                    Play(VfxEvent.SplashBig, SplashPosition());
                _airTime = 0f;
            }

            _wasGrounded = grounded;
        }

        private void OnJumped() => Play(VfxEvent.SplashSmall, SplashPosition());
        private void OnLaneChanged() => Play(VfxEvent.SplashSmall, SplashPosition());
        private void OnObstacleHit(Obstacle _) => Play(VfxEvent.SplashCrash, SplashPosition());
        private void OnWheelSpun(int _, Reward __) => PlayFireworks();
        private void OnAchievementUnlocked(string _) => PlayFireworks();

        private void OnBonusStarted() =>
            _pendingDiveAt = Time.time + _diveDelay; // the splash lands as the camera plunges

        private void OnBonusEnded()
        {
            _pendingDiveAt = -1f;
            Play(VfxEvent.SplashBig, SplashPosition()); // surfacing leap breaks the water
        }

        private Vector3 SplashPosition()
        {
            var p = _player != null ? _player.transform.position : transform.position;
            p.y = _waterY;
            return p;
        }

        private void PlayFireworks()
        {
            var basePos = _player != null ? _player.transform.position : transform.position;
            var pos = basePos + _fireworksOffset;
            pos.x += Random.Range(-_fireworksSpread, _fireworksSpread);
            Play(VfxEvent.Fireworks, pos);
        }

        private void Play(VfxEvent vfxEvent, Vector3 position)
        {
            if (_pool == null || _library == null ||
                !_library.TryGet(vfxEvent, out var prefab, out float lifetime, out float scale))
                return;

            var instance = _pool.Get(prefab, position, Quaternion.identity);
            if (instance == null)
                return;

            instance.transform.localScale = Vector3.one * scale;
            _live.Add(new Live { Instance = instance, ReleaseAt = Time.time + lifetime });
        }
    }
}
