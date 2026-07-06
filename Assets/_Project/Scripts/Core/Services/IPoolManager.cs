using UnityEngine;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Prefab-keyed object pooling to avoid runtime Instantiate/Destroy spikes.</summary>
    public interface IPoolManager : IGameService
    {
        void Prewarm(GameObject prefab, int count);
        GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null);
        void Release(GameObject instance);
        void Clear(GameObject prefab);
        void ClearAll();
    }
}
