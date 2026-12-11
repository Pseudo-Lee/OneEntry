namespace Receiver.Api.Services;

/// <summary>
/// Message contract shared between the receiver and sales worker.
/// </summary>
public sealed record QueueMessage(string SaleId, string Payload);
