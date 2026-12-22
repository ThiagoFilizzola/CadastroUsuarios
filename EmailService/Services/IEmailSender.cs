using System;
using System.Collections.Generic;
using System.Text;

namespace EmailService.Services
{
    internal interface IEmailSender
    {
         Task SendEmailAsync(string to, string subject, string body);
    }
}
