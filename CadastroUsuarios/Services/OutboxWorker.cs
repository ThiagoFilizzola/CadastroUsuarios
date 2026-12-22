using CadastroUsuarios.Entities;
using CadastroUsuarios.Events;
using Dapper;
using Npgsql;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CadastroUsuarios.Services
{
    public class OutboxWorker : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<OutboxWorker> _logger;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public OutboxWorker(IConfiguration configuration, IServiceScopeFactory serviceScopeFactory, ILogger<OutboxWorker> logger)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while(!stoppingToken.IsCancellationRequested)
            {
               await Task.Delay(5000, stoppingToken);

                    await using var connection = new NpgsqlConnection(_connectionString);

                    await connection.OpenAsync();
                    await using var transaction = await connection.BeginTransactionAsync();

                     var sql = @"
                                 WITH messages AS (
                                     SELECT Id
                                     FROM OutboxMessages
                                     WHERE PublishedAt IS NULL
                                       AND RetryCount < 5
                                       AND (LockedUntil IS NULL OR LockedUntil <= NOW())
                                     ORDER BY CreatedAt ASC
                                     LIMIT 10
                                     FOR UPDATE SKIP LOCKED
                                     
                                 )
                                 UPDATE OutboxMessages
                                 SET LockedUntil = NOW() + INTERVAL '2 minutes'
                                 WHERE Id IN (SELECT Id FROM messages)
                                 RETURNING *"; 

                var result = await connection.QueryAsync<OutboxMessage>(sql, transaction: transaction);
                await transaction.CommitAsync();

                foreach (var item in result)
                {
                    try
                    { 
                    if (item is not null)
                    {
                        var content = JsonSerializer.Deserialize<UserCreatedEvent>(item.Content);

                            if (content is not null)
                            {
                                var rabbitUser = new UserCreatedEvent
                                {
                                    Id = content.Id,
                                    Name = content.Name,
                                    Email = content.Email
                                };

                                using var scope = _serviceScopeFactory.CreateScope();

                                var rabbitMqProducer = scope.ServiceProvider.GetRequiredService<RabbitMqProducerService>();

                                await rabbitMqProducer.PublishUserCreatedEventAsync(rabbitUser);


                                var updateSql = @"UPDATE OutboxMessages
                                        SET PublishedAt = current_timestamp,
                                            LockedUntil = NULL
                                        WHERE id = @id";

                                var updateResult = await connection.ExecuteAsync(updateSql, new { id = item.Id });
                            }
                        }
                    }catch(Exception ex)
                    {
                        _logger.LogError(ex,
                                        "Falha ao publicar mensagem da Outbox. MessageId: {MessageId}",
                                        item.Id);

                        var updateSql = @"UPDATE OutboxMessages
                                        SET RetryCount = RetryCount + 1
                                        WHERE id = @id";

                        var updateResult = await connection.ExecuteAsync(updateSql, new { id = item.Id });
                    } 
                }
                
            }
        }
    }
}
