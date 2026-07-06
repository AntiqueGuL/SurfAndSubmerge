using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Characters
{
    /// <summary>
    /// The full character catalog. A single asset referenced by the character service and
    /// the selection UI, so the roster is data-driven — add a character without code.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterDatabase", menuName = "Surf & Submerge/Character Database")]
    public sealed class CharacterDatabase : ScriptableObject
    {
        [SerializeField] private CharacterDefinition[] _characters;

        public IReadOnlyList<CharacterDefinition> Characters => _characters;

        public CharacterDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _characters == null)
                return null;

            for (int i = 0; i < _characters.Length; i++)
                if (_characters[i] != null && _characters[i].Id == id)
                    return _characters[i];

            return null;
        }
    }
}
