using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Boards
{
    /// <summary>
    /// The full surfboard catalog — a single data-driven asset referenced by the board
    /// service and the selection UI.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardDatabase", menuName = "Surf & Submerge/Board Database")]
    public sealed class BoardDatabase : ScriptableObject
    {
        [SerializeField] private BoardDefinition[] _boards;

        public IReadOnlyList<BoardDefinition> Boards => _boards;

        public BoardDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _boards == null)
                return null;

            for (int i = 0; i < _boards.Length; i++)
                if (_boards[i] != null && _boards[i].Id == id)
                    return _boards[i];

            return null;
        }
    }
}
