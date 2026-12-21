using System.ComponentModel.DataAnnotations;

using FleMot.Api.Shared.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FleMot.Api.Features.Search;

[ApiController]
[Authorize]
[EnableRateLimiting("search")]
[Route("api/v1/search")]
public sealed class SearchController(SearchService searchService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SearchResponse>> Search(
        [FromQuery, Required] string word,
        [FromQuery] string? lang,
        [FromQuery] string? to,
        CancellationToken cancellationToken)
    {
        string firebaseUid = User.GetFirebaseUid();
        SearchResponse response = await searchService.SearchAsync(firebaseUid, word, lang, to, cancellationToken);
        return Ok(response);
    }
}
