using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Registry-based screen controller. Screens register themselves by id and the manager
    /// toggles their active state, so screens stay fully decoupled from one another.
    /// </summary>
    public sealed class UIManager : MonoSingleton<UIManager>, IUIManager
    {
        private readonly Dictionary<string, GameObject> _screens = new();

        public string ActiveScreen { get; private set; }

        protected override void OnAwake()
        {
            ServiceLocator.Register<IUIManager>(this);
        }

        public void Register(string screenId, GameObject screen)
        {
            if (string.IsNullOrEmpty(screenId) || screen == null)
                return;

            _screens[screenId] = screen;
            screen.SetActive(false);
        }

        public void Unregister(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return;

            _screens.Remove(screenId);
            if (ActiveScreen == screenId)
                ActiveScreen = null;
        }

        public void Show(string screenId)
        {
            if (!_screens.TryGetValue(screenId, out var screen))
            {
                Debug.LogWarning($"[UIManager] Unknown screen '{screenId}'.");
                return;
            }

            screen.SetActive(true);
            ActiveScreen = screenId;
        }

        public void Hide(string screenId)
        {
            if (!_screens.TryGetValue(screenId, out var screen))
                return;

            screen.SetActive(false);
            if (ActiveScreen == screenId)
                ActiveScreen = null;
        }

        public void HideAll()
        {
            foreach (var screen in _screens.Values)
                screen.SetActive(false);

            ActiveScreen = null;
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
                ServiceLocator.Unregister<IUIManager>();
            base.OnDestroy();
        }
    }
}
