namespace FleMot.Api.Shared.Errors;

// No status code here: only GlobalExceptionHandler knows HTTP (ADR 0003).
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
