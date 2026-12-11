using System.Text.Json;
using Receiver.Api.Contracts;

namespace Receiver.Api.Services;

/// <summary>
/// Coordinates signature validation, idempotent storage, and queue publishing
/// for incoming sales webhooks.
/// </summary>
public sealed class SalesWebhookService : ISalesWebhookService
{
    private readonly ISignatureVerifier _signatureVerifier;
    private readonly IEventStore _eventStore;
    private readonly IQueuePublisher _queuePublisher;

    public SalesWebhookService(
        ISignatureVerifier signatureVerifier,
        IEventStore eventStore,
        IQueuePublisher queuePublisher)
    {
        _signatureVerifier = signatureVerifier;
        _eventStore = eventStore;
        _queuePublisher = queuePublisher;
    }

    public async Task<WebhookResult> ReceiveAsync(
        ReadOnlyMemory<byte> rawBody,
        string signature,
        CancellationToken cancellationToken = default)
    {
        // Validate the raw bytes before deserializing so the signature covers
        // exactly what the sender transmitted.
        if (!_signatureVerifier.IsValid(rawBody.Span, signature))
        {
            throw new InvalidSignatureException();
        }

        var request = JsonSerializer.Deserialize<SaleWebhookRequest>(rawBody.Span)
            ?? throw new InvalidDataException("The webhook body is required.");

        if (string.IsNullOrWhiteSpace(request.SaleId))
        {
            throw new InvalidDataException("The webhook saleId is required.");
        }

        var payload = System.Text.Encoding.UTF8.GetString(rawBody.Span);

        // The sale ID is the idempotency key. Repeated deliveries do not
        // create duplicate event rows.
        var isNew = await _eventStore.TryRecordAsync(
            request.SaleId,
            payload,
            cancellationToken);

        if (!isNew)
        {
            var existing = await _eventStore.GetAsync(
                request.SaleId,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "The existing event could not be loaded.");

            if (!string.Equals(existing.Status, "received", StringComparison.Ordinal))
            {
                return WebhookResult.Duplicate;
            }
        }

        // Publish only after the event has been recorded in Supabase.
        await _queuePublisher.PublishAsync(
            new QueueMessage(request.SaleId, payload),
            cancellationToken);

        await _eventStore.UpdateStatusAsync(
            request.SaleId,
            "queued",
            cancellationToken: cancellationToken);

        return isNew ? WebhookResult.Accepted : WebhookResult.Duplicate;
    }
}

/// <summary>Indicates that a webhook did not pass HMAC validation.</summary>
public sealed class InvalidSignatureException : Exception;
