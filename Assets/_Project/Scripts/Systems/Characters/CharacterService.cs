using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Characters;
using SurfAndSubmerge.Systems.Progression;

namespace SurfAndSubmerge.Systems.Characters
{
    /// <summary>
    /// Character unlock/selection service. All the shared logic lives in
    /// <see cref="UnlockableCollectionService"/>; this class only wires the character
    /// catalog and registers itself as <see cref="ICharacterService"/>.
    /// </summary>
    public sealed class CharacterService : UnlockableCollectionService, ICharacterService
    {
        [SerializeField] private CharacterDatabase _database;

        protected override string SaveKey => "characters";
        protected override IEnumerable<string> StarterIds => GetStarterIds();

        private void Awake() => ServiceLocator.Register<ICharacterService>(this);
        private void OnDestroy() => ServiceLocator.Unregister<ICharacterService>();
        private void Start() => LoadState();

        private IEnumerable<string> GetStarterIds()
        {
            if (_database == null)
                yield break;

            foreach (var def in _database.Characters)
                if (def != null && def.IsStarter && !string.IsNullOrEmpty(def.Id))
                    yield return def.Id;
        }
    }
}
