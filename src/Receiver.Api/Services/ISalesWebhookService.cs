namespace Receiver.Api.Services;

/// <summary>Application service for receiving and queueing sales webhooks.</summary>
public interface ISalesWebhookService
{
    /// <summary>Validates, stores, and queues one raw webhook request.</summary>
    Task<WebhookResult> ReceiveAsync(
        ReadOnlyMemory<byte> rawBody,
        string signature,
        CancellationToken cancellationToken = default);
}

/// <summary>Outcome returned after processing a webhook.</summary>
public enum WebhookResult
{
    Accepted,
    Duplicate
}
