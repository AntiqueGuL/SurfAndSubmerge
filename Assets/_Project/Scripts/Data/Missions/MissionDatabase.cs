using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Missions
{
    /// <summary>The pool of possible missions and how many to offer each day.</summary>
    [CreateAssetMenu(fileName = "MissionDatabase", menuName = "Surf & Submerge/Mission Database")]
    public sealed class MissionDatabase : ScriptableObject
    {
        [SerializeField] private MissionDefinition[] _pool;

        [Tooltip("How many missions to offer per day (capped at the pool size).")]
        [SerializeField, Min(1)] private int _dailyCount = 3;

        public IReadOnlyList<MissionDefinition> Pool => _pool;
        public int DailyCount => _dailyCount;

        public MissionDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _pool == null)
                return null;

            for (int i = 0; i < _pool.Length; i++)
                if (_pool[i] != null && _pool[i].Id == id)
                    return _pool[i];

            return null;
        }
    }
}
