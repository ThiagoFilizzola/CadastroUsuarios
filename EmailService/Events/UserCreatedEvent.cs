using System;
using System.Collections.Generic;
using System.Text;

namespace EmailService.Events
{
    public class UserCreatedEvent
    {
        public string Name { get; set; }
        public string Email { get; set; }
    }
}
