namespace FleMot.Api.Shared.Errors;

public sealed class SameLanguageException()
    : DomainException("same_language", "The learning and translation languages are the same.");
