using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using NotificationService.Domain.DTOs;
using NotificationService.Domain.Interfaces;
using NotificationService.Infrastructure.Messaging;
using RabbitMQ.Client;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client.Events;

namespace NotificationService.Infrastructure.RabbitMq
{
    public class EmailConsumer : BackgroundService
    {
        private readonly RabbitMqConnection _rabbitMqConnection;
        private readonly IEmailService _emailService;
        private readonly ILogger<EmailConsumer> _logger;

        private const string QueueName = "notification.email.queue";

        public EmailConsumer(
            RabbitMqConnection rabbitMqConnection, ILogger<EmailConsumer> logger,
        IEmailService emailService)
        {
            _rabbitMqConnection = rabbitMqConnection;
            _emailService = emailService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Email Otp sending process started");
            var channel = await _rabbitMqConnection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);

                    var message = JsonSerializer.Deserialize<NotificationMessage>(json);

                    if (message == null)
                        throw new Exception("Invalid message payload");
                    _logger.LogInformation("Sending email to {To} with subject {Subject}", message.To, message.Subject);
                    await _emailService.SendProfileMailAsync(
                        message.To,
                        message.Subject,
                        message.Message
                    );

                    _logger.LogInformation("Email sent to {To} successfully", message.To);

                    // ACK only after successful send
                    await channel.BasicAckAsync(
                        deliveryTag: ea.DeliveryTag,
                        multiple: false
                    );
                }
                catch (Exception)
                {
                    // NACK → requeue (or send to DLQ if configured)
                    await channel.BasicNackAsync(
                        deliveryTag: ea.DeliveryTag,
                        multiple: false,
                        requeue: true
                    );
                }
            };

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer
            );

            // Keep service alive
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}
