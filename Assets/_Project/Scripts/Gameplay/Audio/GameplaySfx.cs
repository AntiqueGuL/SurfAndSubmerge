using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Obstacles;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Audio
{
    /// <summary>
    /// The one place gameplay turns into sound: subscribes to every run and meta event
    /// (pickups, jumps, crashes, tsunami, dives, daily wheel, achievements) and rolls the
    /// matching <see cref="SfxLibrary"/> take through <see cref="IAudioManager"/>. Player-rig
    /// references are found automatically when left empty, so it drops into any scene.
    /// </summary>
    public sealed class GameplaySfx : MonoBehaviour
    {
        [SerializeField] private SfxLibrary _library;

        [Header("Player rig (auto-found when empty)")]
        [SerializeField] private RunnerPlayerController _player;
        [SerializeField] private CollectibleCollector _collector;
        [SerializeField] private PlayerObstacleSensor _obstacleSensor;

        [Tooltip("Seconds after the whirlpool sound before the dive splash lands.")]
        [SerializeField, Min(0f)] private float _diveDelay = 0.8f;

        private IAudioManager _audio;
        private IPowerUpController _power;
        private IBonusMode _bonus;
        private ITsunamiEvent _tsunami;
        private IDailyWheel _wheel;
        private IAchievementService _achievements;
        private float _pendingDiveAt = -1f;

        private void Start()
        {
            ServiceLocator.TryGet(out _audio);

            if (_player == null)
                _player = FindFirstObjectByType<RunnerPlayerController>();
            if (_collector == null)
                _collector = FindFirstObjectByType<CollectibleCollector>();
            if (_obstacleSensor == null)
                _obstacleSensor = FindFirstObjectByType<PlayerObstacleSensor>();

            if (_player != null)
            {
                _player.OnJumped += OnJumped;
                _player.OnSlideStarted += OnSlideStarted;
                _player.OnLaneChanged += OnLaneChanged;
            }

            if (_collector != null)
                _collector.OnCollected += OnCollected;
            if (_obstacleSensor != null)
                _obstacleSensor.OnObstacleHit += OnObstacleHit;

            if (ServiceLocator.TryGet(out _power))
                _power.OnActivated += OnPowerUpActivated;
            if (ServiceLocator.TryGet(out _bonus))
            {
                _bonus.OnStarted += OnBonusStarted;
                _bonus.OnEnded += OnBonusEnded;
            }
            if (ServiceLocator.TryGet(out _tsunami))
                _tsunami.OnStarted += OnTsunamiStarted;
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
                _player.OnSlideStarted -= OnSlideStarted;
                _player.OnLaneChanged -= OnLaneChanged;
            }

            if (_collector != null)
                _collector.OnCollected -= OnCollected;
            if (_obstacleSensor != null)
                _obstacleSensor.OnObstacleHit -= OnObstacleHit;

            if (_power != null)
                _power.OnActivated -= OnPowerUpActivated;
            if (_bonus != null)
            {
                _bonus.OnStarted -= OnBonusStarted;
                _bonus.OnEnded -= OnBonusEnded;
            }
            if (_tsunami != null)
                _tsunami.OnStarted -= OnTsunamiStarted;
            if (_wheel != null)
                _wheel.OnSpun -= OnWheelSpun;
            if (_achievements != null)
                _achievements.OnUnlocked -= OnAchievementUnlocked;
        }

        private void Update()
        {
            if (_pendingDiveAt >= 0f && Time.time >= _pendingDiveAt)
            {
                _pendingDiveAt = -1f;
                Play(SfxEvent.Dive);
            }
        }

        private void OnCollected(Collectible collectible) =>
            Play(collectible.Kind == CollectibleKind.Pearl ? SfxEvent.PearlCollect : SfxEvent.CoinCollect);

        private void OnJumped() => Play(SfxEvent.Jump);
        private void OnSlideStarted() => Play(SfxEvent.Slide);
        private void OnLaneChanged() => Play(SfxEvent.LaneChange);
        private void OnObstacleHit(Obstacle _) => Play(SfxEvent.Crash);
        private void OnPowerUpActivated(PowerUpType _) => Play(SfxEvent.PowerUpPickup);
        private void OnTsunamiStarted() => Play(SfxEvent.TsunamiWarning);
        private void OnWheelSpun(int _, Reward __) => Play(SfxEvent.DailyReward);
        private void OnAchievementUnlocked(string _) => Play(SfxEvent.AchievementUnlocked);

        private void OnBonusStarted()
        {
            Play(SfxEvent.WhirlpoolEnter);
            _pendingDiveAt = Time.time + _diveDelay; // the splash lands as the camera plunges
        }

        private void OnBonusEnded()
        {
            _pendingDiveAt = -1f;
            Play(SfxEvent.Surface);
        }

        private void Play(SfxEvent sfxEvent)
        {
            if (_audio != null && _library != null &&
                _library.TryPick(sfxEvent, out var clip, out float volume, out float pitch))
                _audio.PlaySfx(clip, volume, pitch);
        }
    }
}
