using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Features.Search;

public sealed class SearchRateLimitOptions
{
    public const string SectionName = "SearchRateLimit";

    // Not nullable: a missing or misspelled key gives 0, which the startup check rejects, instead of no limit.
    [Range(1, int.MaxValue)]
    public int SearchesPerMinute { get; init; }
}
