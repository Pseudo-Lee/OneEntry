using System.Security.Cryptography;
using System.Text;

namespace Receiver.Api.Services;

/// <summary>
/// Verifies the Base64-encoded HMAC-SHA256 signature sent with a webhook.
/// </summary>
public sealed class HmacSignatureVerifier : ISignatureVerifier
{
    private readonly byte[] _secret;

    public HmacSignatureVerifier(IConfiguration configuration)
    {
        var secret = configuration["Webhook:Secret"]
            ?? configuration["WEBHOOK_SECRET"];

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "A webhook secret is required in Webhook:Secret or WEBHOOK_SECRET.");
        }

        _secret = Encoding.UTF8.GetBytes(secret);
    }

    public bool IsValid(ReadOnlySpan<byte> rawBody, string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        byte[] providedSignature;
        try
        {
            providedSignature = Convert.FromBase64String(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        // HMAC must be calculated over the original request bytes, not a
        // re-serialized JSON object whose formatting could differ.
        using var hmac = new HMACSHA256(_secret);
        var expectedSignature = hmac.ComputeHash(rawBody.ToArray());
        return CryptographicOperations.FixedTimeEquals(
            expectedSignature,
            providedSignature);
    }
}
