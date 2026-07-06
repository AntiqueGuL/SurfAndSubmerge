using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Systems.Season
{
    /// <summary>Serializable snapshot of the current season's progress, persisted via ISaveManager.</summary>
    [Serializable]
    public sealed class SeasonSaveData
    {
        public int seasonIndex;
        public int points;
        public List<int> claimed;
    }
}
