using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Features.Users;

public sealed record UpdateLanguagesRequest(
    [Required] string LearningLanguage,
    [Required] string TranslationLanguage);
