using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Bonus
{
    /// <summary>
    /// Shows the underwater visuals only while the bonus is active. The root holds the
    /// bubbles, light shafts, corals and fish schools; toggling it keeps those effects (and
    /// their cost) off during normal play. Reacts to <see cref="IBonusMode"/> events.
    /// </summary>
    public sealed class UnderwaterAmbience : MonoBehaviour
    {
        [Tooltip("Parent of the underwater effects (bubbles, light beams, corals, fish schools).")]
        [SerializeField] private GameObject _environmentRoot;

        private IBonusMode _bonus;

        private void Start()
        {
            SetVisible(false);

            if (ServiceLocator.TryGet(out _bonus))
            {
                _bonus.OnStarted += Show;
                _bonus.OnEnded += Hide;
            }
        }

        private void OnDestroy()
        {
            if (_bonus == null)
                return;

            _bonus.OnStarted -= Show;
            _bonus.OnEnded -= Hide;
        }

        private void Show() => SetVisible(true);
        private void Hide() => SetVisible(false);

        private void SetVisible(bool visible)
        {
            if (_environmentRoot != null)
                _environmentRoot.SetActive(visible);
        }
    }
}
