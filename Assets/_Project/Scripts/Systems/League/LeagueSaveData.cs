using System;

namespace SurfAndSubmerge.Systems.League
{
    /// <summary>Serializable snapshot of league progress, persisted via ISaveManager.</summary>
    [Serializable]
    public sealed class LeagueSaveData
    {
        public int points;
    }
}
