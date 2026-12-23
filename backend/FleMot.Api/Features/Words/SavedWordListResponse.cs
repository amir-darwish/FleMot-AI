namespace FleMot.Api.Features.Words;

public sealed record SavedWordListResponse(
    IReadOnlyList<SavedWordResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
