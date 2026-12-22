using MailKit;
using MailKit.Net.Smtp;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Text;

namespace EmailService.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly string _host;
        private readonly int _port;
        private readonly string _username;
        private readonly string _password;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public SmtpEmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
            _host = _configuration["Smtp:Host"];
            _port = int.Parse(_configuration["Smtp:Port"]);
            _username = _configuration["Smtp:Username"];
            _password = _configuration["Smtp:Password"];
            _fromEmail = _configuration["Smtp:FromEmail"];
            _fromName = _configuration["Smtp:FromName"];

        }
        public async Task SendEmailAsync(string to, string subject, string body)
        {
            using var mime = new MimeMessage();
            var builder = new BodyBuilder();
            builder.TextBody = body;

            mime.From.Add(new MailboxAddress(_fromName, _fromEmail));
            mime.To.Add(MailboxAddress.Parse(to));
            mime.Subject = subject;
            mime.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(_host, _port, MailKit.Security.SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(_username, _password);
            await smtp.SendAsync(mime);
            await smtp.DisconnectAsync(true);
        }
    }
}
