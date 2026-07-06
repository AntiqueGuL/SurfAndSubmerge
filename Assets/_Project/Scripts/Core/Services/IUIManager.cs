using UnityEngine;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Registry-based screen controller. Screens register themselves by id; the manager
    /// toggles visibility, so screens never reference one another directly.
    /// </summary>
    public interface IUIManager : IGameService
    {
        string ActiveScreen { get; }

        void Register(string screenId, GameObject screen);
        void Unregister(string screenId);
        void Show(string screenId);
        void Hide(string screenId);
        void HideAll();
    }
}
