using FleMot.Api.Features.Users;

namespace FleMot.Api.Tests;

public class DailySearchCounterTests
{
    [Fact]
    public void CountToday_AfterMidnightUtc_StartsAgainAtZero()
    {
        // Arrange
        ManualTimeProvider clock = new ManualTimeProvider
        {
            UtcNow = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero),
        };
        DailySearchCounter counter = new DailySearchCounter(clock);
        Guid userId = Guid.NewGuid();
        counter.Record(userId, "maison", "fr", "en");
        int beforeMidnight = counter.CountToday(userId);

        // Act
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        int afterMidnight = counter.CountToday(userId);

        // Assert
        Assert.Equal(1, beforeMidnight);
        Assert.Equal(0, afterMidnight);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
