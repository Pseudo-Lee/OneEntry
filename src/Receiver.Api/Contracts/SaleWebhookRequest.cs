using System.Text.Json.Serialization;

namespace Receiver.Api.Contracts;

public sealed record SaleWebhookRequest(
    [property: JsonPropertyName("saleId")] string SaleId);
