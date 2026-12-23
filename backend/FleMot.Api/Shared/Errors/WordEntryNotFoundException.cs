namespace FleMot.Api.Shared.Errors;

public sealed class WordEntryNotFoundException()
    : DomainException("word_entry_not_found", "The word entry to save does not exist.");
