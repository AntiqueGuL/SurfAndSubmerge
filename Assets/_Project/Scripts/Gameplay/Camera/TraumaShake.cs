using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Cameras
{
    /// <summary>
    /// Trauma-based additive camera shake. Callers add trauma; it decays over time and the
    /// visible shake scales with trauma² for a punchy, natural falloff. Perlin noise keeps
    /// the motion smooth rather than jittery — cheap enough to run every frame on mobile.
    /// </summary>
    public sealed class TraumaShake
    {
        private readonly float _maxOffset;
        private readonly float _maxRoll;
        private readonly float _frequency;
        private readonly float _decay;
        private readonly float _seed;

        private float _trauma;

        public bool IsActive => _trauma > 0f;

        public TraumaShake(float maxOffset = 0.6f, float maxRoll = 4f, float frequency = 22f, float decay = 1.4f)
        {
            _maxOffset = maxOffset;
            _maxRoll = maxRoll;
            _frequency = frequency;
            _decay = decay;
            _seed = Random.value * 100f;
        }

        public void Add(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        /// <summary>Decays trauma and outputs the current positional offset and roll (degrees).</summary>
        public void Tick(float deltaTime, float time, out Vector3 positionOffset, out float roll)
        {
            _trauma = Mathf.Max(0f, _trauma - _decay * deltaTime);
            float shake = _trauma * _trauma;
            float t = time * _frequency;

            positionOffset = new Vector3(
                (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f,
                (Mathf.PerlinNoise(_seed + 10f, t) - 0.5f) * 2f,
                0f) * (_maxOffset * shake);

            roll = (Mathf.PerlinNoise(_seed + 20f, t) - 0.5f) * 2f * _maxRoll * shake;
        }
    }
}
