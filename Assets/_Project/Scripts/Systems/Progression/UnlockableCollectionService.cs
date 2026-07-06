using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Progression
{
    /// <summary>Serializable snapshot of an unlockable collection, persisted via ISaveManager.</summary>
    [Serializable]
    public sealed class CollectionSaveData
    {
        public List<string> unlocked;
        public string selected;
    }

    /// <summary>
    /// Shared unlock + selection + persistence for any collection of unlockable items
    /// (characters, boards, …). A concrete service only supplies its save key and the set
    /// of starter ids; everything else — state, events, saving — lives here once.
    /// </summary>
    public abstract class UnlockableCollectionService : MonoBehaviour
    {
        private readonly HashSet<string> _unlocked = new();
        private List<string> _unlockedView = new();
        private string _selectedId;
        private ISaveManager _save;

        public string SelectedId => _selectedId;
        public IReadOnlyList<string> UnlockedIds => _unlockedView;

        public event Action<string> OnSelectionChanged;
        public event Action<string> OnUnlocked;

        /// <summary>Storage key, unique per collection (e.g. "characters", "boards").</summary>
        protected abstract string SaveKey { get; }

        /// <summary>Ids always unlocked; also define the default selection order.</summary>
        protected abstract IEnumerable<string> StarterIds { get; }

        /// <summary>Call from the concrete service's Start (after services have registered).</summary>
        protected void LoadState()
        {
            ServiceLocator.TryGet(out _save);

            foreach (var id in StarterIds)
                if (!string.IsNullOrEmpty(id))
                    _unlocked.Add(id);

            var data = _save?.Load<CollectionSaveData>(SaveKey, null);
            if (data != null)
            {
                if (data.unlocked != null)
                    foreach (var id in data.unlocked)
                        if (!string.IsNullOrEmpty(id))
                            _unlocked.Add(id);

                _selectedId = data.selected;
            }

            RebuildView();

            if (string.IsNullOrEmpty(_selectedId) || !_unlocked.Contains(_selectedId))
                _selectedId = DefaultSelection();
        }

        private string DefaultSelection()
        {
            foreach (var id in StarterIds)
                if (!string.IsNullOrEmpty(id))
                    return id;

            foreach (var id in _unlocked)
                return id;

            return null;
        }

        public bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && _unlocked.Contains(id);

        public bool Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || !_unlocked.Add(id))
                return false;

            RebuildView();
            Persist();
            OnUnlocked?.Invoke(id);
            return true;
        }

        public bool Select(string id)
        {
            if (string.IsNullOrEmpty(id) || id == _selectedId || !_unlocked.Contains(id))
                return false;

            _selectedId = id;
            Persist();
            OnSelectionChanged?.Invoke(id);
            return true;
        }

        private void RebuildView() => _unlockedView = new List<string>(_unlocked);

        private void Persist() =>
            _save?.Save(SaveKey, new CollectionSaveData
            {
                unlocked = new List<string>(_unlocked),
                selected = _selectedId
            });
    }
}
