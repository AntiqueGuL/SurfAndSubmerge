using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Track
{
    /// <summary>
    /// Animated ocean for one water tile: builds its own subdivided grid mesh and rolls two
    /// crossing sine wave trains through it every frame, plus a slow texture scroll. Phases
    /// are computed from <b>world</b> position, so the leap-frogging tiles stay seamless — a
    /// wave crest crosses tile borders without a visible joint. Purely visual: the flat
    /// BoxCollider underneath remains the ground the CharacterController surfs on. While the
    /// underwater bonus is active, the same tile calms into a sandy seabed: waves flatten to a
    /// gentle ripple and the material swaps once the dive is mostly done (the splash masks it).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WaterSurface : MonoBehaviour
    {
        [Header("Grid")]
        [SerializeField] private Vector2 _size = new(24f, 40f);
        [SerializeField] private Vector2Int _segments = new(20, 32);

        [Header("Wave train A (broad swell)")]
        [SerializeField, Min(0f)] private float _amplitudeA = 0.14f;
        [SerializeField, Min(0.5f)] private float _wavelengthA = 14f;
        [SerializeField] private float _speedA = 1.6f;

        [Header("Wave train B (diagonal chop)")]
        [SerializeField, Min(0f)] private float _amplitudeB = 0.07f;
        [SerializeField, Min(0.5f)] private float _wavelengthB = 5.5f;
        [SerializeField] private float _speedB = 2.6f;

        [Header("Texture scroll (UV / second)")]
        [SerializeField] private Vector2 _scroll = new(0.015f, 0.05f);
        [SerializeField] private Vector2 _tiling = new(4f, 6f);

        [Header("Underwater bonus (sea floor)")]
        [Tooltip("Sandy seabed look swapped in while diving. Leave empty to keep the water material.")]
        [SerializeField] private Material _seabedMaterial;
        [Tooltip("Wave amplitude scale while submerged — calm ripples instead of open-ocean swell.")]
        [SerializeField, Range(0f, 1f)] private float _seabedAmplitudeScale = 0.15f;
        [SerializeField, Min(0.05f)] private float _diveBlendSeconds = 1.2f;
        [Tooltip("A real sand floor rendered this far below the water line. The dive camera sits " +
                 "~2 units under the surface looking at a bottomless void, so the reef needs actual " +
                 "ground beneath it; the reef creatures' height bands are tuned to stand on this.")]
        [SerializeField, Min(0f)] private float _floorDepth = 4.5f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        private Mesh _mesh;
        private Vector3[] _vertices;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Material _surfaceMaterial;
        private IBonusMode _bonus;
        private float _dive; // 0 = surface, 1 = fully submerged, eased
        private bool _showingSeabed;

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
            _surfaceMaterial = _renderer.sharedMaterial;
            BuildGrid();
            CreateSeabedFloor();
        }

        /// <summary>
        /// One flat sand quad per tile, hanging <see cref="_floorDepth"/> under it. Each tile
        /// carries its own patch, so the leap-frogging that keeps the water endless keeps the
        /// seabed endless too. On the surface it hides under the opaque water; during the dive
        /// it is the ground the reef stands on. Purely visual — no collider, so nothing about
        /// the CharacterController's ground or obstacle sensing changes.
        /// </summary>
        private void CreateSeabedFloor()
        {
            if (_seabedMaterial == null)
                return;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "SeabedFloor";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0f, -_floorDepth, 0f);
            floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // flat, facing up
            floor.transform.localScale = new Vector3(_size.x, _size.y, 1f);

            var floorRenderer = floor.GetComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = _seabedMaterial;
            floorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Start() => ServiceLocator.TryGet(out _bonus);

        private void BuildGrid()
        {
            int vx = _segments.x + 1;
            int vz = _segments.y + 1;
            _vertices = new Vector3[vx * vz];
            var uvs = new Vector2[_vertices.Length];
            var triangles = new int[_segments.x * _segments.y * 6];

            for (int z = 0; z < vz; z++)
            {
                for (int x = 0; x < vx; x++)
                {
                    float u = x / (float)_segments.x;
                    float v = z / (float)_segments.y;
                    _vertices[z * vx + x] = new Vector3((u - 0.5f) * _size.x, 0f, (v - 0.5f) * _size.y);
                    uvs[z * vx + x] = new Vector2(u, v);
                }
            }

            int t = 0;
            for (int z = 0; z < _segments.y; z++)
            {
                for (int x = 0; x < _segments.x; x++)
                {
                    int i = z * vx + x;
                    triangles[t++] = i;
                    triangles[t++] = i + vx;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + vx;
                    triangles[t++] = i + vx + 1;
                }
            }

            _mesh = new Mesh { name = "WaterGrid" };
            _mesh.MarkDynamic(); // vertices stream every frame
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            // Waves never exceed the amplitudes; padded bounds avoid per-frame recalculation.
            var bounds = _mesh.bounds;
            bounds.Expand(new Vector3(0f, (_amplitudeA + _amplitudeB) * 2f + 0.5f, 0f));
            _mesh.bounds = bounds;

            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Update()
        {
            bool diving = _bonus != null && _bonus.IsActive;
            _dive = Mathf.MoveTowards(_dive, diving ? 1f : 0f, Time.deltaTime / _diveBlendSeconds);
            SwapSeabedMaterial();

            float amplitudeScale = Mathf.Lerp(1f, _seabedAmplitudeScale, _dive);
            float time = Time.time;
            float kA = 2f * Mathf.PI / _wavelengthA;
            float kB = 2f * Mathf.PI / _wavelengthB;
            Vector3 origin = transform.position;

            for (int i = 0; i < _vertices.Length; i++)
            {
                var v = _vertices[i];
                float wx = origin.x + v.x;
                float wz = origin.z + v.z;

                // World-space phases keep neighbouring (and recycled) tiles continuous.
                float wave = (Mathf.Sin(wz * kA + time * _speedA) * _amplitudeA
                           + Mathf.Sin((wx + wz) * 0.7071f * kB + time * _speedB) * _amplitudeB) * amplitudeScale;
                _vertices[i].y = wave;
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateNormals();

            // Slow foam drift over the surface.
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(_tiling.x, _tiling.y, time * _scroll.x, time * _scroll.y));
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Swaps mid-blend rather than at the extremes — the dive splash/fog masks the pop.</summary>
        private void SwapSeabedMaterial()
        {
            if (_seabedMaterial == null)
                return;

            bool wantSeabed = _dive > 0.5f;
            if (wantSeabed == _showingSeabed)
                return;

            _showingSeabed = wantSeabed;
            _renderer.sharedMaterial = wantSeabed ? _seabedMaterial : _surfaceMaterial;
        }
    }
}
