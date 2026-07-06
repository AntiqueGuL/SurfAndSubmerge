using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Season;
using SurfAndSubmerge.Systems.Missions;

namespace SurfAndSubmerge.Systems.Season
{
    /// <summary>
    /// Owns the rolling 30-day season: resolves the current window from the calendar, resets
    /// points/claims on rollover (live, even mid-session), swaps the seasonal mission pool in,
    /// converts completed missions into season points and pays milestone claims through
    /// <see cref="IRewardService"/>. Registers as <see cref="ISeasonService"/>.
    /// </summary>
    public sealed class SeasonService : MonoBehaviour, ISeasonService
    {
        private const string SaveKey = "season";

        [SerializeField] private SeasonDatabase _database;

        [Tooltip("Season points granted per completed daily mission.")]
        [SerializeField, Min(0)] private int _pointsPerMission = 20;

        private readonly HashSet<int> _claimed = new();
        private ISaveManager _save;
        private IMissionService _missions;
        private SeasonDefinition _current;
        private DateTime _nextRollover = DateTime.MaxValue;

        public int SeasonIndex { get; private set; } = -1;
        public string SeasonId => _current != null ? _current.Id : null;
        public int DayOfSeason => _database != null ? _database.DayFor(DateTime.Now) : 0;
        public int DaysRemaining => _database != null ? Mathf.Max(0, _database.DurationDays - DayOfSeason) : 0;
        public int Points { get; private set; }

        public string ActiveEventLabel
        {
            get
            {
                if (_current?.Events == null)
                    return null;

                int day = DayOfSeason;
                foreach (var ev in _current.Events)
                    if (day >= ev.StartDay && day < ev.StartDay + ev.DurationDays)
                        return ev.Label;

                return null;
            }
        }

        public event Action OnSeasonChanged;
        public event Action<int> OnPointsChanged;
        public event Action<int> OnMilestoneClaimed;

        private void Awake() => ServiceLocator.Register<ISeasonService>(this);

        private void OnDestroy()
        {
            ServiceLocator.Unregister<ISeasonService>();
            if (_missions != null)
                _missions.OnCompleted -= OnMissionCompleted;
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            if (ServiceLocator.TryGet(out _missions))
                _missions.OnCompleted += OnMissionCompleted;

            Resolve();
        }

        private void Update()
        {
            if (DateTime.Now >= _nextRollover)
                Resolve(); // season flipped while playing
        }

        private void Resolve()
        {
            if (_database == null)
                return;

            var now = DateTime.Now;
            int index = _database.IndexFor(now);
            _current = _database.SeasonAt(index);
            _nextRollover = _database.Epoch.AddDays((index + 1) * (double)Mathf.Max(1, _database.DurationDays));

            if (index == SeasonIndex)
                return;

            bool wasLive = SeasonIndex >= 0;
            SeasonIndex = index;

            // Same season as the save: restore. A new one: progress starts clean.
            var data = _save?.Load<SeasonSaveData>(SaveKey, null);
            Points = 0;
            _claimed.Clear();
            if (data != null && data.seasonIndex == index)
            {
                Points = Mathf.Max(0, data.points);
                if (data.claimed != null)
                    foreach (int i in data.claimed)
                        _claimed.Add(i);
            }
            else
            {
                Persist();
            }

            // Rotate the seasonal mission pool in (null restores the default daily pool).
            if (_missions is MissionService missionService)
                missionService.OverridePool(_current != null ? _current.MissionPool : null);

            if (wasLive)
                OnSeasonChanged?.Invoke();
        }

        private void OnMissionCompleted(IMissionState _) => AddPoints(_pointsPerMission);

        public void AddPoints(int points)
        {
            if (points <= 0)
                return;

            Points += points;
            Persist();
            OnPointsChanged?.Invoke(Points);
        }

        public bool IsMilestoneClaimed(int milestoneIndex) => _claimed.Contains(milestoneIndex);

        public bool TryClaimMilestone(int milestoneIndex)
        {
            if (_current?.Milestones == null ||
                milestoneIndex < 0 || milestoneIndex >= _current.Milestones.Length)
                return false;

            var milestone = _current.Milestones[milestoneIndex];
            if (Points < milestone.Points || !_claimed.Add(milestoneIndex))
                return false;

            if (ServiceLocator.TryGet<IRewardService>(out var rewards))
                rewards.Grant(milestone.Reward);

            Persist();
            OnMilestoneClaimed?.Invoke(milestoneIndex);
            return true;
        }

        public float GetEventMultiplier(SeasonEventKind kind)
        {
            if (_current?.Events == null || kind == SeasonEventKind.None)
                return 1f;

            float multiplier = 1f;
            int day = DayOfSeason;
            foreach (var ev in _current.Events)
                if (ev.Kind == kind && day >= ev.StartDay && day < ev.StartDay + ev.DurationDays)
                    multiplier *= Mathf.Max(1f, ev.Multiplier);

            return multiplier;
        }

        private void Persist()
        {
            if (_save == null)
                return;

            var data = new SeasonSaveData
            {
                seasonIndex = SeasonIndex,
                points = Points,
                claimed = new List<int>(_claimed)
            };
            _save.Save(SaveKey, data);
        }
    }
}
