namespace Receiver.Api.Services;

public interface IEventStore
{
    Task<bool> TryRecordAsync(
        string saleId,
        string payload,
        CancellationToken cancellationToken = default);

    Task<EventRecord?> GetAsync(
        string saleId,
        CancellationToken cancellationToken = default);

    Task UpdateStatusAsync(
        string saleId,
        string status,
        int? attemptCount = null,
        string? lastError = null,
        CancellationToken cancellationToken = default);
}
