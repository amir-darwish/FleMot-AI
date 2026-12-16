using FleMot.Api.Shared.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleMot.Api.Features.Users;

[ApiController]
[Authorize]
[Route("api/v1/me")]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MeResponse>> Get(CancellationToken cancellationToken)
    {
        string firebaseUid = User.GetFirebaseUid();
        MeResponse response = await userService.GetOrCreateAsync(firebaseUid, cancellationToken);
        return Ok(response);
    }

    [HttpPut("languages")]
    public async Task<ActionResult<MeResponse>> UpdateLanguages(
        UpdateLanguagesRequest request,
        CancellationToken cancellationToken)
    {
        string firebaseUid = User.GetFirebaseUid();
        MeResponse response = await userService.UpdateLanguagesAsync(firebaseUid, request, cancellationToken);
        return Ok(response);
    }
}
