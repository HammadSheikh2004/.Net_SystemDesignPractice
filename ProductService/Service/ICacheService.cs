namespace ProductService.Service
{
    public interface ICacheService
    {
        Task<T?> GetDataAsync<T>(string cacheKey);
        Task SetDataAsync<T>(string cacheKey, T data);
        Task DeleteDataAsync<T>(string cacheKey);
    }
}
