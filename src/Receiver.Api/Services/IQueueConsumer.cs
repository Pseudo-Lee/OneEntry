namespace Receiver.Api.Services;

public interface IQueueConsumer
{
    IAsyncEnumerable<QueueMessage> ReadAllAsync(
        CancellationToken cancellationToken = default);
}
