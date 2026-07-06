using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// The menu's living ocean: builds a grid plane at startup and rolls two crossing sine
    /// swells plus a fine ripple through its vertices. Sized for a phone menu (a ~45×45 grid),
    /// so the per-frame update stays trivial.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class MenuOcean : MonoBehaviour
    {
        [SerializeField, Min(2)] private int _segments = 45;
        [SerializeField, Min(1f)] private float _size = 80f;
        [SerializeField] private float _swellHeight = 0.35f;
        [SerializeField] private float _rippleHeight = 0.08f;
        [SerializeField] private float _speed = 0.7f;

        private Mesh _mesh;
        private Vector3[] _base;
        private Vector3[] _animated;

        private void Awake()
        {
            BuildGrid();
        }

        private void BuildGrid()
        {
            int verts = (_segments + 1) * (_segments + 1);
            _base = new Vector3[verts];
            _animated = new Vector3[verts];
            var uv = new Vector2[verts];

            for (int z = 0, i = 0; z <= _segments; z++)
                for (int x = 0; x <= _segments; x++, i++)
                {
                    _base[i] = new Vector3((x / (float)_segments - 0.5f) * _size, 0f,
                                           (z / (float)_segments - 0.5f) * _size);
                    uv[i] = new Vector2(x / (float)_segments, z / (float)_segments);
                }

            var triangles = new int[_segments * _segments * 6];
            for (int z = 0, t = 0; z < _segments; z++)
                for (int x = 0; x < _segments; x++)
                {
                    int i = z * (_segments + 1) + x;
                    triangles[t++] = i;
                    triangles[t++] = i + _segments + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + _segments + 1;
                    triangles[t++] = i + _segments + 2;
                }

            _mesh = new Mesh { name = "MenuOcean" };
            _mesh.vertices = _base;
            _mesh.uv = uv;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Update()
        {
            float t = Time.time * _speed;
            for (int i = 0; i < _base.Length; i++)
            {
                var v = _base[i];
                float y = Mathf.Sin(v.x * 0.14f + t) * _swellHeight
                        + Mathf.Sin(v.z * 0.1f - t * 0.8f + 1.7f) * _swellHeight * 0.8f
                        + Mathf.Sin((v.x + v.z) * 0.45f + t * 2.1f) * _rippleHeight;
                _animated[i] = new Vector3(v.x, y, v.z);
            }

            _mesh.vertices = _animated;
            _mesh.RecalculateNormals();
        }
    }
}
