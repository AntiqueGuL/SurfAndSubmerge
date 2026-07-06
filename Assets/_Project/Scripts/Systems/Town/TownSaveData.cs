using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Systems.Town
{
    /// <summary>Serializable snapshot of the town's building levels, persisted via ISaveManager.</summary>
    [Serializable]
    public sealed class TownSaveData
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public int level;
        }

        public List<Entry> buildings;
    }
}
