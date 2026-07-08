using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Vfx
{
    /// <summary>
    /// Eases the global Bloom override's intensity up while diving and back down on the way out
    /// — same blend-on-<see cref="IBonusMode"/> pattern as the fog, camera background and seabed
    /// material. HDR is off for mobile bandwidth, so the Volume's Bloom threshold is tuned low
    /// (~0.85-0.95) to still catch the additive god-ray/caustic highlights in LDR.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class UnderwaterBloomController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _surfaceIntensity = 0f;
        [SerializeField, Min(0f)] private float _underwaterIntensity = 0.45f;
        [SerializeField, Min(0.05f)] private float _blendSeconds = 1.2f;

        private Volume _volume;
        private Bloom _bloom;
        private IBonusMode _bonus;
        private float _blend;

        private void Awake()
        {
            _volume = GetComponent<Volume>();
            if (_volume == null)
            {
                Debug.LogWarning("[UnderwaterBloomController] No Volume component found.", this);
                return;
            }
            if (_volume.profile == null || !_volume.profile.TryGet(out _bloom))
                Debug.LogWarning("[UnderwaterBloomController] No Bloom override on this Volume's profile.", this);
        }

        private void Start() => ServiceLocator.TryGet(out _bonus);

        private void Update()
        {
            if (_volume == null || _bloom == null)
                return;

            bool diving = _bonus != null && _bonus.IsActive;
            _blend = Mathf.MoveTowards(_blend, diving ? 1f : 0f, Time.deltaTime / _blendSeconds);
            _bloom.intensity.value = Mathf.Lerp(_surfaceIntensity, _underwaterIntensity, _blend);
        }
    }
}
