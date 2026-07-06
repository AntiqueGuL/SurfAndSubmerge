using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Obstacles
{
    /// <summary>
    /// The obstacle catalog. A single data-driven asset the spawner draws from and other
    /// tools can inspect.
    /// </summary>
    [CreateAssetMenu(fileName = "ObstacleDatabase", menuName = "Surf & Submerge/Obstacle Database")]
    public sealed class ObstacleDatabase : ScriptableObject
    {
        [SerializeField] private ObstacleDefinition[] _obstacles;

        public IReadOnlyList<ObstacleDefinition> Obstacles => _obstacles;

        public ObstacleDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _obstacles == null)
                return null;

            for (int i = 0; i < _obstacles.Length; i++)
                if (_obstacles[i] != null && _obstacles[i].Id == id)
                    return _obstacles[i];

            return null;
        }

        public ObstacleDefinition GetRandom() =>
            _obstacles != null && _obstacles.Length > 0
                ? _obstacles[Random.Range(0, _obstacles.Length)]
                : null;
    }
}
