namespace Receiver.Api.Services;

public sealed record EventRecord(
    string SaleId,
    string Status,
    string Payload,
    int AttemptCount,
    string? LastError);
