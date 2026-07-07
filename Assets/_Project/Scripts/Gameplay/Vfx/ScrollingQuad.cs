using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Vfx
{
    /// <summary>
    /// Slowly scrolls a quad's texture offset via a MaterialPropertyBlock — the same trick
    /// <c>WaterSurface</c> uses for its foam drift, reused here for anything that just needs a
    /// bit of idle motion (light shafts, caustics) without a custom shader. Cheap: one Vector4
    /// write per frame, no per-vertex work.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class ScrollingQuad : MonoBehaviour
    {
        [Tooltip("UV units per second, X/Y independently.")]
        [SerializeField] private Vector2 _speed = new(0f, 0.05f);
        [SerializeField] private Vector2 _tiling = Vector2.one;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        private Renderer _renderer;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float t = Time.time;
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(_tiling.x, _tiling.y, t * _speed.x, t * _speed.y));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
