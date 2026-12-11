using System.Threading.Channels;

namespace Receiver.Api.Services;

/// <summary>
/// Lightweight queue used for local experiments. Production uses SQS because
/// an in-memory channel is lost when a Lambda execution environment stops.
/// </summary>
public sealed class InMemoryQueue : IQueuePublisher, IQueueConsumer
{
    private readonly Channel<QueueMessage> _channel =
        Channel.CreateUnbounded<QueueMessage>();

    public ValueTask PublishAsync(
        QueueMessage message,
        CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<QueueMessage> ReadAllAsync(
        CancellationToken cancellationToken = default) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
