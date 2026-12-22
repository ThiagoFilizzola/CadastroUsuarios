using CadastroUsuarios.Application.Interfaces;
using CadastroUsuarios.Entities;
using CadastroUsuarios.Events;
using CadastroUsuarios.Exceptions;
using CadastroUsuarios.Observability;
using Dapper;
using Npgsql;
using OpenTelemetry.Trace;
using System.Diagnostics;
using System.Text.Json;


namespace CadastroUsuarios.Services
{
    public class UserService : IUserService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<UserService> _logger;
        private readonly IRedisCacheService _redis;
        private readonly RedisCircuitBreaker _circuitBreaker;
        public UserService(IConfiguration configuration, ILogger<UserService> logger, IRedisCacheService redis, RedisCircuitBreaker circuitBreaker)
        {
            _configuration = configuration;
            _logger = logger;
            _redis = redis;
            _circuitBreaker = circuitBreaker;
        }
        public async Task<IEnumerable<Users>> GetUsers()
        {
            string? cachedUsers = null;
            bool isRedisUp = false;

            try
            {
                if(_circuitBreaker.CanExecute())
                { 
                     cachedUsers = await _redis.GetCache("users:all");
                    _circuitBreaker.RegisterSuccess();
                    isRedisUp = true;

                }
            }
            catch(Exception ex)
            {
                _logger.LogWarning(ex, "Redis unavailable. Continuing without cache.");
                _circuitBreaker.RegisterFailure();
            }

            if (cachedUsers is not null)
            {
                try
                {
                    var cachedUsersList = JsonSerializer.Deserialize<List<Users>>(cachedUsers);

                    if (cachedUsersList is not null)
                    {
                        return cachedUsersList;
                    }

                    _logger.LogWarning("Redis cache contains an empty or invalid users list.");
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Invalid JSON in Redis cache. Falling back to PostgreSQL.");
                }
            }


            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            var sql = "SELECT * FROM Users";
          
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var usersList = (await connection.QueryAsync<Users>(sql)).ToList();

                var serializedUsers = JsonSerializer.Serialize(usersList);
                try 
                {
                    if(isRedisUp)
                    {
                        if (_circuitBreaker.CanExecute())
                        {
                            await _redis.SetCache("users:all", serializedUsers, TimeSpan.FromMinutes(5));
                            _circuitBreaker.RegisterSuccess();
                        }
                    }
   
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis unavailable. Continuing without cache.");
                    _circuitBreaker.RegisterFailure();
                    isRedisUp = false;
                }

                return usersList;
            }
        }

        public async Task<Users> GetUserById(int id)
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            var sql = "SELECT * FROM Users WHERE id = @id";
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                var users = await connection.QueryFirstOrDefaultAsync<Users>(sql, new { Id = id });
                return users;
            }
        }


        public async Task<Users> AddUser(Users user)
        {
            using var activity = Telemetry.Source.StartActivity("AddUser");
            activity.SetTag("user.operation", "CreateUser");
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            var checkCpf = await CpfExists(user.Cpf);

            activity.SetTag("user.cpf_exists", checkCpf);

            if (checkCpf)
            {
                activity.SetStatus(ActivityStatusCode.Error, "CPF já cadastrado.");
                throw new DuplicateCpfException("CPF já cadastrado.");
                
            }

            var sql = @"
                    INSERT INTO Users (Name, Age, Country, Cpf, Email)
                    VALUES (@Name, @Age, @Country, @Cpf, @Email)
                    RETURNING Id";

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                var id = await connection.ExecuteScalarAsync<int>(
                    sql,
                    user,
                    transaction
                );

                user.Id = id;

                var rabbitUser = new UserCreatedEvent
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email
                };

                var outboxMessage = new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    EventType = "UserCreated",
                    Content = JsonSerializer.Serialize(rabbitUser),
                    CreatedAt = DateTime.UtcNow,
                    PublishedAt = null,
                    RetryCount = 0
                };

                var sqlOutbox = @"
            INSERT INTO OutboxMessages
            (Id, EventType, Content, CreatedAt, PublishedAt, RetryCount)
            VALUES
            (@Id, @EventType, CAST(@Content AS JSONB), @CreatedAt, @PublishedAt, @RetryCount)";

                await connection.ExecuteAsync(
                    sqlOutbox,
                    outboxMessage,
                    transaction
                );

                await transaction.CommitAsync();
            }
            catch (PostgresException ex) when (
                ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync();

                _logger.LogWarning(ex, "Violação de chave única ao cadastrar usuário.");

                throw new DuplicateCpfException("CPF já cadastrado.");
            }
            catch (Exception ex)
            {
                activity.SetStatus(ActivityStatusCode.Error, ex.Message);
                await transaction.RollbackAsync();

                _logger.LogError(ex, "Erro ao inserir usuário e mensagem na Outbox.");

                throw;
            }

            try
            {
                if (_circuitBreaker.CanExecute())
                {
                    await _redis.KeyDeleteAsync("users:all");
                    _circuitBreaker.RegisterSuccess();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis unavailable. Continuing without cache.");
                _circuitBreaker.RegisterFailure();
            }

            return user;
        }



        public async Task<Users> UpdateUser(Users user, int id)
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            var sql = @"
                        UPDATE Users
                        SET Name = @Name,
                            Age = @Age,
                            Country = @Country,
                            Cpf = @Cpf,
                            Email = @Email
                        WHERE Id = @id
                        RETURNING *";

            await using var connection = new NpgsqlConnection(connectionString);

            await connection.OpenAsync();

            Users? updatedUser;

            try
            {
                 updatedUser = await connection.QuerySingleOrDefaultAsync<Users>(
                    sql,
                new
                {
                    user.Name,
                    user.Age,
                    user.Country,
                    user.Cpf,
                    user.Email,
                    Id = id
                }
                );
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                throw new DuplicateCpfException("CPF já cadastrado.");
            }


            try
            {
                if (updatedUser is not null)
                {
                    if (_circuitBreaker.CanExecute())
                    {
                        await _redis.KeyDeleteAsync("users:all");
                        _circuitBreaker.RegisterSuccess();
                    }

                }
            }
            catch(Exception ex)
            {
                _logger.LogWarning(ex, "Redis unavailable. Continuing without cache.");
                _circuitBreaker.RegisterFailure();
            }

            

            return updatedUser;
        }

        public async Task<Users> RemoveUser(int id)
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            var sql = @"
                        DELETE FROM Users
                        WHERE Id = @Id
                        RETURNING *";

            await using var connection = new NpgsqlConnection(connectionString);

            await connection.OpenAsync();

            var removedUser = await connection.QuerySingleOrDefaultAsync<Users>(sql, new { Id = id });

            try 
            {
                if (removedUser is not null)
                {

                    if (_circuitBreaker.CanExecute())
                    {
                        await _redis.KeyDeleteAsync("users:all");
                        _circuitBreaker.RegisterSuccess();
                    }
                }

            }catch(Exception ex)
            {
                _logger.LogWarning(ex, "Redis unavailable. Continuing without cache.");
                _circuitBreaker.RegisterFailure();
            }

            return removedUser;
        }

        public async Task<bool> CpfExists(string cpf)
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            var sql = @"SELECT EXISTS (
                                    SELECT 1
                                    FROM Users
                                    WHERE Cpf = @Cpf
                                );";



            await using var connection = new NpgsqlConnection(connectionString);

            await connection.OpenAsync();

            var response = await connection.ExecuteScalarAsync<bool>(sql, new {Cpf = cpf});

            

            return response;
        }
    }
}
