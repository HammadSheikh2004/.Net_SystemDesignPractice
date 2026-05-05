
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace ProductService.Service
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache cache;
        public CacheService(IDistributedCache _cache)
        {
            this.cache = _cache;
        }
        public async Task<T?> GetDataAsync<T>(string cacheKey)
        {
            string? data = await cache.GetStringAsync(cacheKey);
            if (string.IsNullOrEmpty(data)) 
            {
                return default;
            }
            return JsonSerializer.Deserialize<T>(data!);
        }

        public async Task DeleteDataAsync<T>(string cacheKey) => await cache.RemoveAsync(cacheKey);

        public async Task SetDataAsync<T>(string cacheKey, T data)
        {
            var options = new DistributedCacheEntryOptions()
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
            };
            await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(data), options);
        }
    }
}
