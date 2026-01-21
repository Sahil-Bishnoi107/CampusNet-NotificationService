using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NotificationService.Domain.Interfaces;
using SendGrid.Helpers.Mail;
using SendGrid;
using System.Net;
using Twilio.Http;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Email
{
    public class SendGridEmailSender : IEmailService
    {
        private readonly SendGridClient _client;
        private readonly string _from;
        private readonly ILogger<SendGridEmailSender> _logger;

        public SendGridEmailSender(IConfiguration config,ILogger<SendGridEmailSender> logger)
        {
            _client = new SendGridClient(config["SendGrid:ApiKey"]);
            _from = config["SendGrid:FromEmail"];
            _logger = logger;
        }

        public async Task SendAuthMailAsync(string to, string subject, string message)
        {
            _logger.LogInformation(message);
            var email = MailHelper.CreateSingleEmail(
                new EmailAddress(_from),
                new EmailAddress(to),
                subject,
                message,
                message
            );

            var res = await _client.SendEmailAsync(email);
            var body = await res.Body.ReadAsStringAsync();

            if (res.StatusCode != HttpStatusCode.Accepted)
            {
                _logger.LogInformation("EmailOtp rejected with code {code} and message : {body}", res.StatusCode, body);
                throw new Exception(
                    $"SendGrid failed. Status: {res.StatusCode}, Body: {body}"
                );
            }
        }

        public async Task SendProfileMailAsync(string to, string subject, string message)
        {
            var email = MailHelper.CreateSingleEmail(
                new EmailAddress(_from),
                new EmailAddress(to),
                subject,
                message,
                message
            );

            var res =   await _client.SendEmailAsync(email);
            var body = await res.Body.ReadAsStringAsync();

            if (res.StatusCode != HttpStatusCode.Accepted)
            {
                _logger.LogInformation("EmailOtp rejected with code {code} and message : {body}",res.StatusCode,body);
                throw new Exception(
                    $"SendGrid failed. Status: {res.StatusCode}, Body: {body}"
                );
            }
        }
    }
}
