using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using NotificationService.Domain.DTOs;
using NotificationService.Domain.Interfaces;
using NotificationService.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Infrastructure.RabbitMq
{
    public class SmsConsumer : BackgroundService
    {
        private readonly RabbitMqConnection _rabbitMqConnection;
        private readonly ISmsSender _smsSender;

        private const string QueueName = "notification.sms.queue";

        public SmsConsumer(
            RabbitMqConnection rabbitMqConnection,
            ISmsSender smsSender)
        {
            _rabbitMqConnection = rabbitMqConnection;
            _smsSender = smsSender;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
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

                    var message =
                        JsonSerializer.Deserialize<NotificationMessage>(json);

                    if (message == null)
                        throw new Exception("Invalid SMS payload");

                    await _smsSender.SendAsync(
                        message.To,
                        message.Message
                    );

                    // ACK only after successful SMS send
                    await channel.BasicAckAsync(
                        deliveryTag: ea.DeliveryTag,
                        multiple: false
                    );
                }
                catch (Exception)
                {
                    // NACK → requeue (DLQ later)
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

            // keep worker alive
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}
