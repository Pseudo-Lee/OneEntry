using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Receiver.Api.Services;

namespace Receiver.Api.Controllers;

/// <summary>
/// HTTP entry point for incoming sale webhooks.
/// </summary>
[ApiController]
[Route("webhooks/sales")]
public class SalesWebhookController : ControllerBase
{
    private readonly ISalesWebhookService _webhookService;
    private readonly ILogger<SalesWebhookController> _logger;

    public SalesWebhookController(
        ISalesWebhookService webhookService,
        ILogger<SalesWebhookController> logger)
    {
        _webhookService = webhookService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        // Read the body without deserializing it so HMAC verification can use
        // the exact bytes received from the webhook sender.
        await using var body = new MemoryStream();
        await Request.Body.CopyToAsync(body, cancellationToken);
        var rawBody = body.ToArray();
        var signature = Request.Headers["X-Signature"].ToString();

        try
        {
            var result = await _webhookService.ReceiveAsync(
                rawBody,
                signature,
                cancellationToken);

            _logger.LogInformation(
                "Accepted sale webhook with result {Result}",
                result);
            return Ok();
        }
        catch (InvalidSignatureException)
        {
            _logger.LogWarning("Rejected webhook: invalid signature");
            return Unauthorized();
        }
        catch (JsonException)
        {
            return BadRequest();
        }
        catch (InvalidDataException)
        {
            return BadRequest();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to process sale webhook");
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }
}
