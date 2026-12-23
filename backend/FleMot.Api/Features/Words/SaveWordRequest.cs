using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Features.Words;

// Nullable, because a missing Guid would become all zeros and give 404 instead of 400.
public sealed record SaveWordRequest([Required] Guid? WordEntryId);
