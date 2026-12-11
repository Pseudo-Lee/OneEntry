namespace Receiver.Api.Services;

/// <summary>Stored event state returned from the events table.</summary>
public sealed record EventRecord(
    string SaleId,
    string Status,
    string Payload,
    int AttemptCount,
    string? LastError);
