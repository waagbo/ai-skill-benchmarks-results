using TaskBoard.Web.Features.Auth;

namespace TaskBoard.UnitTests;

public sealed class FailedSignInLimiterTests
{
    private readonly FakeClock _clock = new();

    [Fact]
    public void Refuses_an_address_after_twenty_attempts_that_were_not_successful()
    {
        var limiter = new FailedSignInLimiter(_clock);
        for (var i = 0; i < 20; i++)
        {
            Assert.True(limiter.TryStart("a", out _));
        }

        Assert.False(limiter.TryStart("a", out _));
        Assert.True(limiter.TryStart("b", out _));
    }

    [Fact]
    public void Successful_attempts_do_not_count()
    {
        var limiter = new FailedSignInLimiter(_clock);

        for (var i = 0; i < 100; i++)
        {
            Assert.True(limiter.TryStart("a", out var attempt));
            limiter.Succeeded("a", attempt);
        }
    }

    [Fact]
    public void Allows_the_address_again_after_five_minutes()
    {
        var limiter = new FailedSignInLimiter(_clock);
        for (var i = 0; i < 20; i++)
        {
            limiter.TryStart("a", out _);
        }

        _clock.Now += TimeSpan.FromMinutes(5);

        Assert.True(limiter.TryStart("a", out _));
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
