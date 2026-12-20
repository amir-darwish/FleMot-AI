namespace FleMot.Api.Shared.Errors;

// A wait time, not an HTTP header: the global handler turns it into Retry-After (ADR 0003).
public sealed class DailySearchLimitReachedException(TimeSpan timeUntilReset)
    : DomainException("daily_search_limit_reached", "The user's plan allows no more new words today.")
{
    public TimeSpan TimeUntilReset { get; } = timeUntilReset;
}
