using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Weather
{
    /// <summary>
    /// Minimal score source: distance travelled × a factor. A stand-in for the full scoring
    /// service — anything reading <see cref="IScoreProvider"/> keeps working when it's replaced.
    /// </summary>
    public sealed class DistanceScoreProvider : MonoBehaviour, IScoreProvider
    {
        [SerializeField] private Transform _player;
        [Tooltip("Score points earned per world unit travelled forward.")]
        [SerializeField, Min(0.01f)] private float _pointsPerUnit = 1f;

        private float _startZ;
        private int _score;

        public int Score => _score;
        public event Action<int> OnScoreChanged;

        private void Awake() => ServiceLocator.Register<IScoreProvider>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IScoreProvider>();

        private void Start()
        {
            if (_player != null)
                _startZ = _player.position.z;
        }

        private void Update()
        {
            if (_player == null)
                return;

            int score = Mathf.Max(0, Mathf.FloorToInt((_player.position.z - _startZ) * _pointsPerUnit));
            if (score != _score)
            {
                _score = score;
                OnScoreChanged?.Invoke(score);
            }
        }
    }
}
