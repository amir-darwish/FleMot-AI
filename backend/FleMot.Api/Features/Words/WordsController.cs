using FleMot.Api.Shared.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleMot.Api.Features.Words;

[ApiController]
[Authorize]
[Route("api/v1/words")]
public sealed class WordsController(SavedWordService savedWordService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SavedWordResponse>> Save(
        SaveWordRequest request,
        CancellationToken cancellationToken)
    {
        string firebaseUid = User.GetFirebaseUid();

        // Never null here: [ApiController] has already answered 400 for a missing id.
        Guid wordEntryId = request.WordEntryId!.Value;
        SavedWordResponse response = await savedWordService.SaveAsync(firebaseUid, wordEntryId, cancellationToken);

        // Not CreatedAtAction: it needs an endpoint that reads one saved word, and v1 has none.
        return Created($"/api/v1/words/{response.Id}", response);
    }
}
