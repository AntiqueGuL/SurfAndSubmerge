using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Audio;

namespace SurfAndSubmerge.UI
{
    /// <summary>
    /// Drop-on component: plays the MenuClick take from the <see cref="SfxLibrary"/> whenever
    /// this button is pressed. Add it to the button prefab once and every menu clicks alike.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonClickSound : MonoBehaviour
    {
        [SerializeField] private SfxLibrary _library;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Play);

        private void Play()
        {
            if (_library != null &&
                ServiceLocator.TryGet<IAudioManager>(out var audio) &&
                _library.TryPick(SfxEvent.MenuClick, out var clip, out float volume, out float pitch))
                audio.PlaySfx(clip, volume, pitch);
        }
    }
}
