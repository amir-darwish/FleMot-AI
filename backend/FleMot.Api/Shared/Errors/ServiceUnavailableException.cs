namespace FleMot.Api.Shared.Errors;

public sealed class ServiceUnavailableException()
    : DomainException("service_unavailable", "The example generator is down, too slow, or gave a bad answer.");
