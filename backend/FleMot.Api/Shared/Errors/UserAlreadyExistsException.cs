namespace FleMot.Api.Shared.Errors;

public sealed class UserAlreadyExistsException()
    : DomainException("user_already_exists", "A user with this Firebase uid already exists.");
