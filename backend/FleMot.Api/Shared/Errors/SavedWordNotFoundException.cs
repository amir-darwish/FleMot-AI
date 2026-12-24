namespace FleMot.Api.Shared.Errors;

// The same answer for an unknown id and for another user's word, so the API never reveals that an id exists.
public sealed class SavedWordNotFoundException()
    : DomainException("saved_word_not_found", "The saved word does not exist, or it belongs to another user.");
