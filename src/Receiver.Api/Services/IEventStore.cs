namespace Receiver.Api.Services;

/// <summary>Persistence operations for webhook event records.</summary>
public interface IEventStore
{
    /// <summary>Creates an event if its sale ID has not been seen before.</summary>
    Task<bool> TryRecordAsync(
        string saleId,
        string payload,
        CancellationToken cancellationToken = default);

    /// <summary>Loads an event by its idempotency key.</summary>
    Task<EventRecord?> GetAsync(
        string saleId,
        CancellationToken cancellationToken = default);

    /// <summary>Updates processing status and optional failure details.</summary>
    Task UpdateStatusAsync(
        string saleId,
        string status,
        int? attemptCount = null,
        string? lastError = null,
        CancellationToken cancellationToken = default);
}
