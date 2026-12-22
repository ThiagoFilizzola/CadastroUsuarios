using EmailService;
using EmailService.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
var host = builder.Build();
host.Run();
