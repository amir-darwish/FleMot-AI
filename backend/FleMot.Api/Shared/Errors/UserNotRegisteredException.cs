namespace FleMot.Api.Shared.Errors;

public sealed class UserNotRegisteredException()
    : DomainException("user_not_registered", "The user does not exist yet. GET /api/v1/me creates it.");
