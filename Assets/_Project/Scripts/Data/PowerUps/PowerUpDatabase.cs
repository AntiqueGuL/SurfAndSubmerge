using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.PowerUps
{
    /// <summary>The power-up catalog — a single data-driven asset drawn from by the spawner.</summary>
    [CreateAssetMenu(fileName = "PowerUpDatabase", menuName = "Surf & Submerge/Power-Up Database")]
    public sealed class PowerUpDatabase : ScriptableObject
    {
        [SerializeField] private PowerUpDefinition[] _powerUps;

        public IReadOnlyList<PowerUpDefinition> PowerUps => _powerUps;

        public PowerUpDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _powerUps == null)
                return null;

            for (int i = 0; i < _powerUps.Length; i++)
                if (_powerUps[i] != null && _powerUps[i].Id == id)
                    return _powerUps[i];

            return null;
        }

        public PowerUpDefinition GetByType(PowerUpType type)
        {
            if (_powerUps == null)
                return null;

            for (int i = 0; i < _powerUps.Length; i++)
                if (_powerUps[i] != null && _powerUps[i].Type == type)
                    return _powerUps[i];

            return null;
        }
    }
}
