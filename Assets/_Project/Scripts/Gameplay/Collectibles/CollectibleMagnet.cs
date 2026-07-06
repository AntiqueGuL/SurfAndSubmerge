using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Collectibles
{
    /// <summary>
    /// Pulls nearby collectibles toward the player when active. Radius is off (0) by default
    /// and typically set by the equipped board's Magnet perk. Uses a non-allocating overlap
    /// query with a fixed buffer so it stays GC-free every frame on mobile.
    /// </summary>
    public sealed class CollectibleMagnet : MonoBehaviour
    {
        [SerializeField] private LayerMask _collectibleLayer;
        [SerializeField, Min(0f)] private float _pullSpeed = 14f;
        [SerializeField, Min(1)] private int _maxTargets = 16;

        /// <summary>Attraction radius in world units. 0 disables the magnet.</summary>
        public float Radius { get; set; }

        private Collider[] _buffer;

        private void Awake() => _buffer = new Collider[_maxTargets];

        private void Update()
        {
            if (Radius <= 0f)
                return;

            int count = Physics.OverlapSphereNonAlloc(transform.position, Radius, _buffer, _collectibleLayer);
            if (count == 0)
                return;

            Vector3 self = transform.position;
            float step = _pullSpeed * Time.deltaTime;

            for (int i = 0; i < count; i++)
            {
                if (_buffer[i].TryGetComponent(out Collectible collectible) && collectible.IsMagnetic)
                {
                    Transform t = collectible.transform;
                    t.position = Vector3.MoveTowards(t.position, self, step);
                }
            }
        }
    }
}
