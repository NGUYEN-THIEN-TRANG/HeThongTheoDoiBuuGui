
using System.Text.Json;
using DichVuThongBao.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace DichVuThongBao.Services;

public sealed class RabbitMqConsumerService(
    IConfiguration configuration,
    ILogger<RabbitMqConsumerService> logger) : BackgroundService
{
    private const string QueueName = "buugui_status_changed";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var section = configuration.GetSection("RabbitMQ");

        var factory = new ConnectionFactory
        {
            HostName = section["HostName"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:HostName"),
            Port = section.GetValue<int>("Port"),
            UserName = section["UserName"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:UserName"),
            Password = section["Password"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:Password"),
            VirtualHost = section["VirtualHost"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:VirtualHost"),
            AutomaticRecoveryEnabled = true
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var eventData =
                    JsonSerializer.Deserialize<BuuGuiStatusChangedEvent>(
                        eventArgs.Body.Span);

                if (eventData is null)
                {
                    logger.LogWarning(
                        "Received an empty or invalid event message.");

                    await channel.BasicNackAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                logger.LogInformation(
                    """
                    Received shipment status event:
                    TrackingCode: {TrackingCode}
                    Sender: {Sender}
                    Receiver: {Receiver}
                    Location: {Location}
                    Status: {Status}
                    Time: {Time}
                    Note: {Note}
                    """,
                    eventData.TrackingCode,
                    eventData.Sender,
                    eventData.Receiver,
                    eventData.Location,
                    eventData.Status,
                    eventData.Time,
                    eventData.Note);

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false);
            }
            catch (JsonException ex)
            {
                logger.LogError(
                    ex,
                    "Cannot deserialize shipment event.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error processing shipment event.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "RabbitMQ Consumer is listening on queue {QueueName}.",
            QueueName);

        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}
