using Microsoft.AspNetCore.Mvc.Formatters;
using RabbitMQ.Client;

namespace CadastroUsuarios.Services
{
    
    
    public class RabbitMqConnectionProvider
    {
        private readonly IConfiguration _configuration;
        private IConnection? _connection;
        private SemaphoreSlim _semaphore;

        public RabbitMqConnectionProvider(IConfiguration configuration)
        {
            _configuration = configuration;
            _semaphore = new SemaphoreSlim(1, 1);

        }

        public async Task<IConnection> GetConnectionAsync()
        {
            if (_connection is not null && _connection.IsOpen)
            { 
               
                    return _connection;
                
            }
            await _semaphore.WaitAsync();

            try 
            {
                if (_connection is not null && _connection.IsOpen)
                {
                    return _connection;
                }

                var factory = new ConnectionFactory
                {
                    HostName = _configuration["RabbitMQ:HostName"],
                    Port = int.Parse(_configuration["RabbitMQ:Port"]),
                    UserName = _configuration["RabbitMQ:UserName"],
                    Password = _configuration["RabbitMQ:Password"],
                };

                _connection = await factory.CreateConnectionAsync();

                return _connection;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    
}
