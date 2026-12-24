using System.ComponentModel.DataAnnotations;

using FleMot.Api.Shared.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleMot.Api.Features.Words;

[ApiController]
[Authorize]
[Route("api/v1/words")]
public sealed class WordsController(SavedWordService savedWordService) : ControllerBase
{
    // The page has a maximum, because page * pageSize must fit in an int.
    [HttpGet]
    public async Task<ActionResult<SavedWordListResponse>> List(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        string firebaseUid = User.GetFirebaseUid();
        SavedWordListResponse response = await savedWordService.ListAsync(firebaseUid, page, pageSize, cancellationToken);
        return Ok(response);
    }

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

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        string firebaseUid = User.GetFirebaseUid();
        await savedWordService.DeleteAsync(firebaseUid, id, cancellationToken);
        return NoContent();
    }
}
