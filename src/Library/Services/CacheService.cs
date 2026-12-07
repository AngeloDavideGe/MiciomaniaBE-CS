using Microsoft.Extensions.Caching.Memory;
using TaskOption;

namespace IndyLibrary.Service.CacheService
{
    public class CacheService
    {
        private readonly IMemoryCache _cache;

        public CacheService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public async Task<T> GetOrCreate<T>(CacheOptions<T> options)
        {
            return (await _cache.GetOrCreateAsync(options.CacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = options.DurataCache;
                return await options.Task();
            }))!;
        }

        public async Task<T?> UpdateCache<T>(CacheUpdate<T> options)
        {
            if (_cache.TryGetValue(options.CacheKey, out T? currentValue) && currentValue != null)
            {
                T? updatedValue = await options.Task(currentValue);
                _cache.Set(options.CacheKey, updatedValue, options.DurataCache);
                return updatedValue;
            }

            return default;
        }
    }
}
