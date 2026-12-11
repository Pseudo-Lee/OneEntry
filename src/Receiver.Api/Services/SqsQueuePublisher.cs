using System.Text.Json;
using Amazon;
using Amazon.SQS;
using Amazon.SQS.Model;

namespace Receiver.Api.Services;

/// <summary>
/// Publishes accepted webhook messages to the configured Amazon SQS queue.
/// </summary>
public sealed class SqsQueuePublisher : IQueuePublisher
{
    private readonly IAmazonSQS _sqs;
    private readonly string _queueUrl;

    public SqsQueuePublisher(
        IAmazonSQS sqs,
        IConfiguration configuration)
    {
        _sqs = sqs;

        // Environment variables use double underscores for nested .NET
        // configuration keys, so SQS_QUEUE_URL is the preferred Lambda key.
        _queueUrl = configuration["SQS_QUEUE_URL"]
            ?? configuration["Sqs:QueueUrl"]
            ?? throw new InvalidOperationException(
                "The SQS queue URL is required in SQS_QUEUE_URL or Sqs:QueueUrl.");
    }

    public async ValueTask PublishAsync(
        QueueMessage message,
        CancellationToken cancellationToken = default)
    {
        // Serialize the complete message so the worker can recover both the
        // sale identifier and the original webhook payload.
        var request = new SendMessageRequest
        {
            QueueUrl = _queueUrl,
            MessageBody = JsonSerializer.Serialize(message)
        };

        await _sqs.SendMessageAsync(request, cancellationToken);
    }
}
