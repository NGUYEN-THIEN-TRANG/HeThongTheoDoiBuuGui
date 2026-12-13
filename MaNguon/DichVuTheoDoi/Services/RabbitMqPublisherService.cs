
using System.Text.Json;
using DichVuTheoDoi.Events;
using RabbitMQ.Client;

namespace DichVuTheoDoi.Services;

public sealed class RabbitMqPublisherService(
    RabbitMqConnectionService connectionService)
{
    private const string QueueName = "buugui_status_changed";

    public async Task PublishAsync(
        BuuGuiStatusChangedEvent eventData,
        CancellationToken cancellationToken = default)
    {
        var connection = await connectionService.GetConnectionAsync(
            cancellationToken);

        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(eventData);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
