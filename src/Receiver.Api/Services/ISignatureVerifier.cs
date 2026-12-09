namespace Receiver.Api.Services;

public interface ISignatureVerifier
{
    bool IsValid(ReadOnlySpan<byte> rawBody, string signature);
}
