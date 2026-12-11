namespace Receiver.Api.Services;

/// <summary>Abstraction for reading messages from a queue.</summary>
public interface IQueueConsumer
{
    /// <summary>Reads available messages until cancellation is requested.</summary>
    IAsyncEnumerable<QueueMessage> ReadAllAsync(
        CancellationToken cancellationToken = default);
}
