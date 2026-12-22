using StackExchange.Redis;
using System.Runtime.CompilerServices;

namespace CadastroUsuarios.Services
{
    public class RedisCacheService : IRedisCacheService
    {
        private readonly IConnectionMultiplexer _connection;
        private readonly IDatabase _database;

        public RedisCacheService(IConnectionMultiplexer connection)
        {
            _connection = connection;
            _database = connection.GetDatabase();
        }

        public async Task<string?> GetCache(string key)
        {
           var result = await _database.StringGetAsync(key);

            if(result.IsNull)
            {
                return null;
            }
            else
            {
                return result;
            }
        }

        public async Task SetCache(string key, string value, TimeSpan expiration)
        {
            var result = await _database.StringSetAsync(key, value, expiration);
        }

        public async Task KeyDeleteAsync(string key)
        {
           await _database.KeyDeleteAsync(key);
        }
    }
}
