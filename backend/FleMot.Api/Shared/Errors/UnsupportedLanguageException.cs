namespace FleMot.Api.Shared.Errors;

public sealed class UnsupportedLanguageException()
    : DomainException("unsupported_language", "A language tag is not enabled on the server.");
