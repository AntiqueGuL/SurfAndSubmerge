using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Systems.Missions
{
    /// <summary>Persisted daily-mission state: the day it belongs to and each mission's progress.</summary>
    [Serializable]
    public sealed class MissionSaveData
    {
        public string date;
        public List<MissionEntry> entries;
    }

    [Serializable]
    public sealed class MissionEntry
    {
        public string id;
        public int progress;
        public bool claimed;
    }
}
