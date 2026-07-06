using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Achievements;

namespace SurfAndSubmerge.Systems.Achievements
{
    /// <summary>
    /// Owns lifetime achievement stats and unlocks. Meta progress (coins, missions, town,
    /// league) is observed here through service events; run events arrive from the gameplay
    /// scene's AchievementReporter. Unlocks grant their reward through
    /// <see cref="IRewardService"/> and persist immediately; stat writes are throttled to
    /// pause/quit like the mission service. Registers as <see cref="IAchievementService"/>.
    /// </summary>
    public sealed class AchievementService : MonoBehaviour, IAchievementService
    {
        private const string SaveKey = "achievements";

        [SerializeField] private AchievementDatabase _database;

        private readonly HashSet<string> _unlocked = new();
        private long[] _values;
        private ISaveManager _save;
        private IRewardService _rewards;
        private IMissionService _missions;
        private ITownService _town;
        private ILeagueService _league;
        private bool _dirty;

        public int UnlockedCount => _unlocked.Count;

        public event Action<string> OnUnlocked;

        private void Awake()
        {
            _values = new long[Enum.GetValues(typeof(AchievementStat)).Length];
            ServiceLocator.Register<IAchievementService>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IAchievementService>();

            if (_rewards != null)
                _rewards.OnGranted -= OnRewardGranted;
            if (_missions != null)
                _missions.OnCompleted -= OnMissionCompleted;
            if (_town != null)
                _town.OnBuildingChanged -= OnBuildingChanged;
            if (_league != null)
                _league.OnPromoted -= OnPromoted;

            if (_dirty)
                Persist();
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            var data = _save?.Load<AchievementSaveData>(SaveKey, null);
            if (data != null)
            {
                if (data.stats != null)
                    foreach (var entry in data.stats)
                        if (entry.stat >= 0 && entry.stat < _values.Length)
                            _values[entry.stat] = entry.value;

                if (data.unlocked != null)
                    foreach (var id in data.unlocked)
                        if (!string.IsNullOrEmpty(id))
                            _unlocked.Add(id);
            }

            if (ServiceLocator.TryGet(out _rewards))
                _rewards.OnGranted += OnRewardGranted;
            if (ServiceLocator.TryGet(out _missions))
                _missions.OnCompleted += OnMissionCompleted;
            if (ServiceLocator.TryGet(out _town))
                _town.OnBuildingChanged += OnBuildingChanged;
            if (ServiceLocator.TryGet(out _league))
                _league.OnPromoted += OnPromoted;

            // Catch up high-water stats with state loaded before we subscribed.
            if (_town != null)
                ReportMax(AchievementStat.TownLevel, _town.TownLevel);
            if (_league != null)
                ReportMax(AchievementStat.LeagueTier, (int)_league.Tier);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _dirty)
                Persist();
        }

        private void OnApplicationQuit()
        {
            if (_dirty)
                Persist();
        }

        private void OnRewardGranted(Reward reward)
        {
            if (reward.Kind == RewardKind.Coins && reward.Amount > 0)
                Report(AchievementStat.CoinsEarned, reward.Amount);
        }

        private void OnMissionCompleted(IMissionState _) => Report(AchievementStat.MissionsCompleted, 1);
        private void OnBuildingChanged(string _, int __) => ReportMax(AchievementStat.TownLevel, _town.TownLevel);
        private void OnPromoted(LeagueTier tier) => ReportMax(AchievementStat.LeagueTier, (int)tier);

        public void Report(AchievementStat stat, int amount)
        {
            if (stat == AchievementStat.None || amount <= 0)
                return;

            _values[(int)stat] += amount;
            _dirty = true;
            Evaluate(stat);
        }

        public void ReportMax(AchievementStat stat, int value)
        {
            if (stat == AchievementStat.None || value <= _values[(int)stat])
                return;

            _values[(int)stat] = value;
            _dirty = true;
            Evaluate(stat);
        }

        public long GetValue(AchievementStat stat) => _values[(int)stat];

        public bool IsUnlocked(string achievementId) =>
            !string.IsNullOrEmpty(achievementId) && _unlocked.Contains(achievementId);

        private void Evaluate(AchievementStat stat)
        {
            if (_database?.Achievements == null)
                return;

            long value = _values[(int)stat];
            foreach (var def in _database.Achievements)
            {
                if (def == null || def.Stat != stat || value < def.Target ||
                    string.IsNullOrEmpty(def.Id) || !_unlocked.Add(def.Id))
                    continue;

                // A coin reward re-enters via OnRewardGranted; the unlocked set stops any loop.
                if (ServiceLocator.TryGet<IRewardService>(out var rewards))
                    rewards.Grant(def.Reward);

                Persist();
                OnUnlocked?.Invoke(def.Id);
            }
        }

        private void Persist()
        {
            if (_save == null)
                return;

            var data = new AchievementSaveData
            {
                stats = new List<AchievementSaveData.StatEntry>(_values.Length),
                unlocked = new List<string>(_unlocked)
            };
            for (int i = 0; i < _values.Length; i++)
                if (_values[i] != 0)
                    data.stats.Add(new AchievementSaveData.StatEntry { stat = i, value = _values[i] });

            _save.Save(SaveKey, data);
            _dirty = false;
        }
    }
}
