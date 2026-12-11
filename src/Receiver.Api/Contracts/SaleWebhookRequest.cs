using System.Text.Json.Serialization;

namespace Receiver.Api.Contracts;

/// <summary>
/// Minimal sale data accepted by the webhook endpoint.
/// </summary>
public sealed record SaleWebhookRequest(
    [property: JsonPropertyName("saleId")] string SaleId);
