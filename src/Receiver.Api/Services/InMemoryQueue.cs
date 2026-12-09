using System.Threading.Channels;

namespace Receiver.Api.Services;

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
