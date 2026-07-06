using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Missions;

namespace SurfAndSubmerge.Systems.Missions
{
    /// <summary>
    /// Rolls a daily set of missions (deterministic per date), tracks progress reported by
    /// gameplay, and persists via <see cref="ISaveManager"/>. Writes are throttled — only on
    /// completion, claim, roll, and app pause/quit — so per-second survival progress never
    /// hammers mobile storage. Registers as <see cref="IMissionService"/>.
    /// </summary>
    public sealed class MissionService : MonoBehaviour, IMissionService
    {
        private const string SaveKey = "daily_missions";

        [SerializeField] private MissionDatabase _database;

        private readonly List<MissionState> _active = new();
        private ISaveManager _save;
        private MissionDatabase _defaultPool;
        private string _date;
        private bool _dirty;
        private bool _started;

        public IReadOnlyList<IMissionState> ActiveMissions => _active;

        public event Action<IMissionState> OnProgress;
        public event Action<IMissionState> OnCompleted;

        private void Awake()
        {
            _defaultPool = _database;
            ServiceLocator.Register<IMissionService>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IMissionService>();
            if (_dirty)
                Persist();
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            LoadOrRoll();
            _started = true;
        }

        /// <summary>
        /// Season themes swap the mission pool here; null restores the default. Today's saved
        /// progress survives for missions present in both pools, otherwise a fresh set is
        /// rolled for the day.
        /// </summary>
        public void OverridePool(MissionDatabase pool)
        {
            var target = pool != null ? pool : _defaultPool;
            if (target == _database)
                return;

            _database = target;
            if (_started) // before Start, its own LoadOrRoll resolves against the new pool
                LoadOrRoll();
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

        // ---------- Loading / rolling ----------

        private void LoadOrRoll()
        {
            DateTime today = DateTime.Now.Date;
            _date = today.ToString("yyyy-MM-dd");

            var data = _save?.Load<MissionSaveData>(SaveKey, null);
            if (data != null && data.date == _date && data.entries != null && data.entries.Count > 0)
                Restore(data);
            else
                RollDaily(today);
        }

        private void RollDaily(DateTime day)
        {
            _active.Clear();

            if (_database != null && _database.Pool != null && _database.Pool.Count > 0)
            {
                int seed = day.Year * 10000 + day.Month * 100 + day.Day; // stable per calendar day
                foreach (var def in PickDaily(seed))
                    _active.Add(new MissionState(def));
            }

            Persist();
        }

        private List<MissionDefinition> PickDaily(int seed)
        {
            var pool = new List<MissionDefinition>();
            foreach (var def in _database.Pool)
                if (def != null && !string.IsNullOrEmpty(def.Id))
                    pool.Add(def);

            var rng = new System.Random(seed);
            for (int i = pool.Count - 1; i > 0; i--) // Fisher–Yates
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            int count = Mathf.Min(_database.DailyCount, pool.Count);
            return pool.GetRange(0, count);
        }

        private void Restore(MissionSaveData data)
        {
            _active.Clear();
            foreach (var entry in data.entries)
            {
                var def = _database != null ? _database.GetById(entry.id) : null;
                if (def != null)
                    _active.Add(new MissionState(def) { Progress = entry.progress, IsClaimed = entry.claimed });
            }

            // Pool changed and nothing survived — start fresh for today.
            if (_active.Count == 0)
                RollDaily(DateTime.Now.Date);
        }

        // ---------- Progress ----------

        public void ReportProgress(MissionObjective objective, int amount)
        {
            if (amount <= 0)
                return;

            foreach (var mission in _active)
            {
                if (mission.Objective != objective || mission.IsCompleted)
                    continue;

                bool wasCompleted = mission.IsCompleted;
                mission.Progress = Mathf.Min(mission.Target, mission.Progress + amount);
                _dirty = true;

                OnProgress?.Invoke(mission);

                if (!wasCompleted && mission.IsCompleted)
                {
                    OnCompleted?.Invoke(mission);
                    Persist(); // completions are worth a durable write immediately
                }
            }
        }

        public bool TryClaim(string missionId, out int reward)
        {
            reward = 0;
            foreach (var mission in _active)
            {
                if (mission.Id != missionId || !mission.IsCompleted || mission.IsClaimed)
                    continue;

                mission.IsClaimed = true;
                reward = mission.Reward;
                Persist();
                return true;
            }

            return false;
        }

        private void Persist()
        {
            if (_save == null)
                return;

            var data = new MissionSaveData { date = _date, entries = new List<MissionEntry>(_active.Count) };
            foreach (var mission in _active)
                data.entries.Add(new MissionEntry { id = mission.Id, progress = mission.Progress, claimed = mission.IsClaimed });

            _save.Save(SaveKey, data);
            _dirty = false;
        }

        // ---------- Internal state ----------

        private sealed class MissionState : IMissionState
        {
            private readonly MissionDefinition _definition;

            public MissionState(MissionDefinition definition) => _definition = definition;

            public string Id => _definition.Id;
            public string Title => _definition.Title;
            public MissionObjective Objective => _definition.Objective;
            public int Target => _definition.Target;
            public int Reward => _definition.Reward;

            public int Progress { get; set; }
            public bool IsClaimed { get; set; }
            public bool IsCompleted => Progress >= Target;
        }
    }
}
