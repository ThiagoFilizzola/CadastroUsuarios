using EmailService.Events;
using EmailService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace EmailService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private IConnection? _connection;
        private IChannel? _channel;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        private readonly IConfiguration _configuration;

        public Worker(ILogger<Worker> logger, IServiceScopeFactory serviceScopeFactory, IConfiguration configuration)
        {
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:HostName"],
                Port = int.Parse(_configuration["RabbitMQ:Port"]),
                UserName = _configuration["RabbitMQ:UserName"],
                Password = _configuration["RabbitMQ:Password"],
            };

            _connection = await factory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(null, stoppingToken);

           await _channel.QueueDeclareAsync(
                queue: "emails.queue",
                durable: true,
                exclusive: false,
                autoDelete: false
                );
           await _channel.QueueBindAsync(
                queue: "emails.queue",
                exchange: "users.exchange",
                routingKey: "user.created"
                );

            var consumer = new AsyncEventingBasicConsumer(_channel);
           
             consumer.ReceivedAsync += async (sender, eventArgs) =>
                {
                   using var scope =  _serviceScopeFactory.CreateScope();

                   var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                    
                    var body = Encoding.UTF8.GetString(eventArgs.Body.Span);
                    var userCreated = JsonSerializer.Deserialize<UserCreatedEvent>(
                     body,
                     new JsonSerializerOptions
                     {
                         PropertyNameCaseInsensitive = true
                     });

                    if(userCreated is not null)
                    {
                        await emailSender.SendEmailAsync(userCreated.Email, "Boas Vindas!", "Boas vindas! Essa é uma mensagem de teste do RabbitMQ!");
                        await _channel.BasicAckAsync(eventArgs.DeliveryTag, false);
                    }

                    _logger.LogInformation("Mensagem recebida: {Body}", body);
                };

            await _channel.BasicConsumeAsync(
                queue: "emails.queue",
                autoAck: false,
                consumer: consumer
                );
            _logger.LogInformation("Consumer conectado e aguardando mensagens...");

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}