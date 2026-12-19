namespace FleMot.Api.Shared.Errors;

public sealed class InvalidWordException()
    : DomainException("invalid_word", "The searched text is not a word of the learning language.");
