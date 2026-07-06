namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Key-based persistence for serializable game data. Saves land in a memory cache and
    /// flush to disk automatically (timer, pause, focus loss, quit), so callers may save as
    /// often as they like at no I/O cost.
    /// </summary>
    public interface ISaveManager : IGameService
    {
        void Save<T>(string key, T data);
        T Load<T>(string key, T defaultValue = default);
        bool HasKey(string key);
        void Delete(string key);
        void DeleteAll();

        /// <summary>
        /// Writes pending changes to disk now. Flushing is automatic — call this only after
        /// changes that must not be lost (e.g. a purchase).
        /// </summary>
        void Flush();
    }
}
