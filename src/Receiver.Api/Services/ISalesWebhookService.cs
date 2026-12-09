namespace Receiver.Api.Services;

public interface ISalesWebhookService
{
    Task<WebhookResult> ReceiveAsync(
        ReadOnlyMemory<byte> rawBody,
        string signature,
        CancellationToken cancellationToken = default);
}

public enum WebhookResult
{
    Accepted,
    Duplicate
}
