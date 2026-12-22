using CadastroUsuarios.Events;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace CadastroUsuarios.Services
{
    public class RabbitMqProducerService
    {
        private RabbitMqConnectionProvider _rabbitMqConnection;
        private readonly ILogger<RabbitMqProducerService> _logger;

        public RabbitMqProducerService(RabbitMqConnectionProvider rabbitMqConnection, ILogger<RabbitMqProducerService> logger)
        {
           
            _rabbitMqConnection = rabbitMqConnection;
            _logger = logger;
        }
        public async Task PublishUserCreatedEventAsync(UserCreatedEvent user)
        {

            var connection = await _rabbitMqConnection.GetConnectionAsync();
            CreateChannelOptions channelOptions =  new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
            var channel = await connection.CreateChannelAsync(options: channelOptions);
            
            await channel.ExchangeDeclareAsync(
                exchange: "users.exchange",
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false
                );

            var userJson = JsonSerializer.Serialize(user);
            var userBytes = Encoding.UTF8.GetBytes(userJson);

            try 
            {
                await channel.BasicPublishAsync("users.exchange", "user.created", userBytes);
            }
            catch(Exception ex)
            {
                _logger.LogError("A publicação da mensagem falhou: {Ex}", ex);
                throw;
            }
            finally
            {
                await channel.DisposeAsync();
            }  
            
        }
    }
}
