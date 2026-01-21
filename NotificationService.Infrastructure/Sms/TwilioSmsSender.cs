using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Twilio.Types;
using Microsoft.Extensions.Configuration;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using NotificationService.Domain.Interfaces;

namespace NotificationService.Infrastructure.Sms
{
    public class TwilioSmsSender : ISmsSender
    {
        private readonly string _from;

        public TwilioSmsSender(IConfiguration config)
        {
            TwilioClient.Init(
                config["Twilio:AccountSid"],
                config["Twilio:AuthToken"]
            );

            _from = config["Twilio:FromNumber"];
        }

        public async Task SendAsync(string to, string message)
        {
            await MessageResource.CreateAsync(
                to: new PhoneNumber(to),
                from: new PhoneNumber(_from),
                body: message
            );
        }
    }
}
