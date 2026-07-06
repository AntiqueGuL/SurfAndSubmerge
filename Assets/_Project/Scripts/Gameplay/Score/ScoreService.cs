using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Score
{
    /// <summary>
    /// The real scoring service. Accrues distance every frame and takes point additions from
    /// collectibles and near misses, applying the combo and x2 Score multipliers to base points.
    /// Registers as both <see cref="IScoreService"/> and <see cref="IScoreProvider"/> (so weather
    /// and the tsunami boss read live points). Persists the best score.
    /// </summary>
    public sealed class ScoreService : MonoBehaviour, IScoreService
    {
        private const string SaveKey = "best_score";

        [SerializeField] private Transform _player;
        [Tooltip("Score points earned per world unit travelled.")]
        [SerializeField, Min(0f)] private float _pointsPerUnit = 1f;

        private ISaveManager _save;
        private IComboSystem _combo;
        private IPowerUpController _power;
        private ITownService _town;
        private ISeasonService _season;

        private float _startZ;
        private int _distancePoints;

        public int Score { get; private set; }
        public int Best { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<int> OnNewBest;

        private void Awake()
        {
            ServiceLocator.Register<IScoreProvider>(this);
            ServiceLocator.Register<IScoreService>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IScoreProvider>();
            ServiceLocator.Unregister<IScoreService>();
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            ServiceLocator.TryGet(out _combo);
            ServiceLocator.TryGet(out _power);
            ServiceLocator.TryGet(out _town);
            ServiceLocator.TryGet(out _season);

            var data = _save?.Load<ScoreSaveData>(SaveKey, null);
            if (data != null)
                Best = data.best;

            if (_player != null)
                _startZ = _player.position.z;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                FinalizeRun();
        }

        private void Update()
        {
            if (_player == null)
                return;

            // Distance points accrue incrementally so they never overwrite added points.
            int distance = Mathf.Max(0, Mathf.FloorToInt((_player.position.z - _startZ) * _pointsPerUnit));
            if (distance > _distancePoints)
            {
                AddRaw(distance - _distancePoints);
                _distancePoints = distance;
            }
        }

        public void AddPoints(int basePoints)
        {
            if (basePoints <= 0)
                return;

            int multiplier = _combo != null ? Mathf.Max(1, _combo.Multiplier) : 1;
            float scoreMult = _power != null ? Mathf.Max(1f, _power.ScoreMultiplier) : 1f;
            float townMult = 1f + (_town != null ? _town.GetBonus(TownPerk.ScoreBonus) : 0f);
            float eventMult = _season != null ? _season.GetEventMultiplier(SeasonEventKind.ScoreFever) : 1f;
            AddRaw(Mathf.RoundToInt(basePoints * multiplier * scoreMult * townMult * eventMult));
        }

        public void AddRaw(int points)
        {
            if (points <= 0)
                return;

            Score += points;
            OnScoreChanged?.Invoke(Score);

            if (Score > Best)
            {
                Best = Score;
                OnNewBest?.Invoke(Best);
            }
        }

        public void ResetRun()
        {
            Score = 0;
            _distancePoints = 0;
            if (_player != null)
                _startZ = _player.position.z;
            OnScoreChanged?.Invoke(0);
        }

        public void FinalizeRun() => _save?.Save(SaveKey, new ScoreSaveData { best = Best });
    }
}
