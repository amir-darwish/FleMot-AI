namespace FleMot.Api.Shared.Errors;

public sealed class DuplicateWordException()
    : DomainException("duplicate_word", "The user already saved this word.");
