using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Wheel;

namespace SurfAndSubmerge.Systems.DailyWheel
{
    /// <summary>
    /// The once-per-24h reward wheel. Picks a weighted segment, grants it through
    /// <see cref="IRewardService"/>, and persists the last spin time and daily streak. The spin
    /// is consumed (and saved) before the reward is granted, so it can't be farmed by quitting.
    ///
    /// Anti-cheat: there is no server/network time source in this project, so this guards only
    /// against local device-clock rollback (winding the clock back can never reopen a spin that
    /// was already taken) via a persisted "high-water mark" of the latest time ever observed.
    /// A one-time forward jump can still grant an early spin — closing that gap would require a
    /// server time source, out of scope here.
    /// Registers as <see cref="IDailyWheel"/>.
    /// </summary>
    public sealed class DailyWheelService : MonoBehaviour, IDailyWheel
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromHours(24);
        private static readonly TimeSpan StreakGrace = TimeSpan.FromHours(48);

        private const string SaveKey = "daily_wheel";

        [SerializeField] private WheelDefinition _wheel;

        /// <summary>Swappable time source so tests can simulate clock rollback without touching the system clock.</summary>
        public Func<DateTime> NowUtc = () => DateTime.UtcNow;

        private ISaveManager _save;
        private IRewardService _rewards;
        private long _lastSpinUtcTicks;
        private long _highWaterUtcTicks;
        private int _streak;

        public int Streak => _streak;
        public bool CanSpin => _lastSpinUtcTicks == 0L || EffectiveNow() - LastSpin >= Cooldown;

        public double SecondsUntilNextSpin =>
            Math.Max(0d, ((LastSpin + Cooldown) - EffectiveNow()).TotalSeconds);

        public event Action<int, Reward> OnSpun;

        private DateTime LastSpin => new(_lastSpinUtcTicks, DateTimeKind.Utc);

        private void Awake() => ServiceLocator.Register<IDailyWheel>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IDailyWheel>();

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            ServiceLocator.TryGet(out _rewards);

            var data = _save?.Load<WheelSaveData>(SaveKey, null);
            if (data != null)
            {
                _lastSpinUtcTicks = data.lastSpinUtcTicks;
                _highWaterUtcTicks = data.highWaterUtcTicks;
                _streak = data.streak;
            }

            // Establish the high-water mark immediately so a rollback attempted before the
            // first check of the session still gets caught.
            TouchHighWater();
        }

        public bool TrySpin(out int segmentIndex, out Reward reward)
        {
            segmentIndex = -1;
            reward = default;

            if (!CanSpin || _wheel == null || _wheel.Count == 0)
                return false;

            segmentIndex = PickWeighted();
            reward = _wheel.Segments[segmentIndex].Reward;

            var now = EffectiveNow();
            _streak = _lastSpinUtcTicks != 0L && now - LastSpin <= StreakGrace ? _streak + 1 : 1;
            _lastSpinUtcTicks = now.Ticks;
            Persist();

            _rewards?.Grant(reward);
            OnSpun?.Invoke(segmentIndex, reward);
            return true;
        }

        /// <summary>
        /// The clock as far as this service trusts it: never allowed to move backwards relative
        /// to the latest time it has ever observed, so winding the device clock back can't
        /// reopen a spin that was already taken.
        /// </summary>
        private DateTime EffectiveNow()
        {
            TouchHighWater();
            return new DateTime(_highWaterUtcTicks, DateTimeKind.Utc);
        }

        private void TouchHighWater()
        {
            long now = NowUtc().Ticks;
            if (now > _highWaterUtcTicks)
                _highWaterUtcTicks = now;
        }

        private int PickWeighted()
        {
            float total = _wheel.TotalWeight;
            if (total <= 0f)
                return UnityEngine.Random.Range(0, _wheel.Count);

            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < _wheel.Count; i++)
            {
                roll -= Mathf.Max(0f, _wheel.Segments[i].Weight);
                if (roll <= 0f)
                    return i;
            }

            return _wheel.Count - 1;
        }

        private void Persist() => _save?.Save(SaveKey, new WheelSaveData
        {
            lastSpinUtcTicks = _lastSpinUtcTicks,
            highWaterUtcTicks = _highWaterUtcTicks,
            streak = _streak,
        });
    }
}
