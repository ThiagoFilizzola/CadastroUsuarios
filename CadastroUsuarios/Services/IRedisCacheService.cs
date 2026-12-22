namespace CadastroUsuarios.Services
{
    public interface IRedisCacheService
    {
        Task<string?> GetCache(string key);
        Task SetCache(string key, string value, TimeSpan expiration);
        Task KeyDeleteAsync(string key);
    }
}
