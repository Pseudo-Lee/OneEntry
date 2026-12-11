namespace Receiver.Api.Services;

/// <summary>Validates webhook signatures against the configured secret.</summary>
public interface ISignatureVerifier
{
    /// <summary>Checks a signature against the original request bytes.</summary>
    bool IsValid(ReadOnlySpan<byte> rawBody, string signature);
}
