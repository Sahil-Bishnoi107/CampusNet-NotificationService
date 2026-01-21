using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotificationService.Domain.DTOs;
using NotificationService.Domain.Interfaces;
using NotificationService.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Infrastructure.RabbitMq
{
    public class AuthEmailConsumer : BackgroundService
    {
        private readonly RabbitMqConnection _rabbitMqConnection;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthEmailConsumer> _logger;

        private const string ExchangeName = "notification.auth";
        private const string QueueName = "notification.auth.queue";

        public AuthEmailConsumer(
            RabbitMqConnection rabbitMqConnection,
            ILogger<AuthEmailConsumer> logger,
            IEmailService emailService)
        {
            _rabbitMqConnection = rabbitMqConnection;
            _emailService = emailService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Auth email consumer started");

            var channel = await _rabbitMqConnection.CreateChannelAsync();

            // 1️⃣ Declare exchange
            await channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Fanout,
                durable: true
            );

            // 2️⃣ Declare queue
            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            // 3️⃣ Bind queue to exchange (CRITICAL)
            await channel.QueueBindAsync(
                queue: QueueName,
                exchange: ExchangeName,
                routingKey: ""
            );

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    _logger.LogInformation(json);
                    var message = JsonSerializer.Deserialize<NotificationMessage>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    if (message == null)
                        throw new Exception("Invalid message payload");

                    _logger.LogInformation(
                        "Sending auth OTP email to {To}",
                        message.To
                    );

                    await _emailService.SendAuthMailAsync(
                        message.To,
                        message.Subject,
                        message.Message
                    );

                    await channel.BasicAckAsync(ea.DeliveryTag, false);

                    _logger.LogInformation(
                        "Auth OTP email sent successfully to {To}",
                        message.To
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process auth OTP email");

                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        false,
                        requeue: true
                    );
                }
            };

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer
            );

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}
