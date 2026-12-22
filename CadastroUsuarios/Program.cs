using CadastroUsuarios.Application.Interfaces;
using CadastroUsuarios.Middlewares;
using CadastroUsuarios.Services;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Enrichers.Span;
using StackExchange.Redis;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.WithEnvironmentName()
    .Enrich.WithProcessId()
    .Enrich.WithSpan()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [TraceId: {TraceId}] [SpanId: {SpanId}] {SourceContext} {Message:lj}{NewLine}{Exception}")
    .CreateLogger();


var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddControllers();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = ConfigurationOptions.Parse(
        builder.Configuration.GetConnectionString("Redis")
    );
    configuration.ConnectTimeout = 2000;
    configuration.SyncTimeout = 2000;
    configuration.ConnectRetry = 1;
    configuration.AbortOnConnectFail = false;
    configuration.AbortOnConnectFail = false;

    return ConnectionMultiplexer.Connect(configuration);
});
builder.Services.AddScoped<IRedisCacheService, RedisCacheService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<RabbitMqProducerService>();
builder.Services.AddSingleton<RabbitMqConnectionProvider>();
builder.Services.AddSingleton<RedisCircuitBreaker>();
builder.Services.AddHostedService<OutboxWorker>();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(serviceName: "CadastroUsuarios"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource("CadastroUsuarios")
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://jaeger:4318/v1/traces");
            options.Protocol = OtlpExportProtocol.HttpProtobuf;
        })
        .AddNpgsql());
var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DemoMicroservice v1");
    });
}

app.UseAuthorization();

app.MapControllers();

app.Run();