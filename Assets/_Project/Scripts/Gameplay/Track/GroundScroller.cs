using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Track
{
    /// <summary>
    /// Endless ground: recycles a handful of tiles by leap-frogging each one to the front once
    /// it falls behind the player. Cheap and allocation-free — no spawning at runtime.
    /// </summary>
    public sealed class GroundScroller : MonoBehaviour
    {
        [SerializeField] private Transform _player;
        [SerializeField] private Transform[] _tiles;

        [Tooltip("Length of one tile along Z.")]
        [SerializeField, Min(0.1f)] private float _tileLength = 30f;

        [SerializeField, Min(0f)] private float _recycleBehind = 20f;

        private void Update()
        {
            if (_player == null || _tiles == null)
                return;

            foreach (var tile in _tiles)
            {
                if (tile == null)
                    continue;

                if (tile.position.z + _tileLength < _player.position.z - _recycleBehind)
                {
                    Vector3 p = tile.position;
                    p.z = FrontZ() + _tileLength;
                    tile.position = p;
                }
            }
        }

        private float FrontZ()
        {
            float max = float.MinValue;
            foreach (var tile in _tiles)
                if (tile != null)
                    max = Mathf.Max(max, tile.position.z);
            return max;
        }
    }
}
