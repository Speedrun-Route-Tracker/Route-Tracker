using Route_Plugin_Base.Utils;

namespace Route_Plugin_Base
{
    /// <summary>
    ///  Optional helper for plugins that read their stats from game memory. Wraps a <see cref="MemoryHandler"/>
    ///  and adds a short-lived cache so values that are asked for several times in one tick are only read once.
    ///  Plugins call it from <c>Tick</c>; it has no timer or threads of its own.
    /// </summary>
    public abstract class GameStatsBase : IDisposable
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMilliseconds(500);
        private readonly Dictionary<string, (DateTime Timestamp, object Value)> _memoryCache = [];

        protected readonly MemoryHandler memory;

        /// <summary>Address the game's main module is loaded at.</summary>
        protected readonly nint baseAddress;

        protected GameStatsBase(MemoryHandler memory)
        {
            this.memory = memory;
            baseAddress = memory.BaseAddress;
        }

        /// <summary>Every stat the game exposes, keyed by a display label.</summary>
        public abstract Dictionary<string, object> GetStatsAsDictionary();

        /// <summary>Whether the game is on a loading screen or in the main menu. Route progress is not evaluated then.</summary>
        public virtual (bool IsLoading, bool IsMainMenu) GetGameStatus() => (false, false);

        #region Memory reading

        /// <summary>Read through a pointer chain in a 32 bit game (4 byte pointers).</summary>
        protected T Read<T>(nint address, int[] offsets) where T : unmanaged
            => memory.Read<T>(address, offsets, 4);

        /// <summary>Read through a pointer chain in a 64 bit game (8 byte pointers).</summary>
        protected T Read64Bit<T>(nint address, int[] offsets) where T : unmanaged
            => memory.Read<T>(address, offsets, 8);

        protected T ReadWithCache<T>(string cacheKey, nint address, int[] offsets) where T : unmanaged
        {
            if (TryGetCachedValue(cacheKey, out T cached))
                return cached;

            T result = Read<T>(address, offsets);
            StoreInCache(cacheKey, result);
            return result;
        }

        protected T ReadWithCache64Bit<T>(string cacheKey, nint address, int[] offsets) where T : unmanaged
        {
            if (TryGetCachedValue(cacheKey, out T cached))
                return cached;

            T result = Read64Bit<T>(address, offsets);
            StoreInCache(cacheKey, result);
            return result;
        }

        #endregion

        #region Cache

        protected bool TryGetCachedValue<T>(string cacheKey, out T value) where T : unmanaged
        {
            if (_memoryCache.TryGetValue(cacheKey, out var entry) &&
                DateTime.UtcNow - entry.Timestamp < CacheDuration &&
                entry.Value is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }

        protected void StoreInCache(string cacheKey, object value)
            => _memoryCache[cacheKey] = (DateTime.UtcNow, value);

        public void ClearCache() => _memoryCache.Clear();

        #endregion

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
                _memoryCache.Clear();
        }
    }
}
