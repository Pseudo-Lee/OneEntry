namespace Receiver.Api.Services;

/// <summary>Publishes messages to the configured durable queue.</summary>
public interface IQueuePublisher
{
    /// <summary>Publishes one message, honoring request cancellation.</summary>
    ValueTask PublishAsync(
        QueueMessage message,
        CancellationToken cancellationToken = default);
}
