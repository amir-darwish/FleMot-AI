using Microsoft.AspNetCore.Mvc;

namespace FleMot.Api.Tests;

// Test-only endpoint: the API never registers it. Tests add it with AddApplicationPart.
[ApiController]
[Route("test/throw")]
public sealed class ThrowingController : ControllerBase
{
    public const string SecretMessage = "secret-detail-that-must-not-leak";

    [HttpGet]
    public IActionResult Throw()
    {
        throw new InvalidOperationException(SecretMessage);
    }
}
