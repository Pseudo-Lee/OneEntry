namespace Receiver.Api.Services;

public interface IQueuePublisher
{
    ValueTask PublishAsync(
        QueueMessage message,
        CancellationToken cancellationToken = default);
}
