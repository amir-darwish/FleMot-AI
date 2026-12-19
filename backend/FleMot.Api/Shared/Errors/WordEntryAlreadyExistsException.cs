namespace FleMot.Api.Shared.Errors;

public sealed class WordEntryAlreadyExistsException()
    : DomainException("word_entry_already_exists", "An entry for this word and language pair already exists.");
