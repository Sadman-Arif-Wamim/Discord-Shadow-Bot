using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Services;

public sealed class CooldownTrackerTests
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(5);

    [Fact]
    public void First_use_is_allowed_and_repeat_is_blocked_with_time_left()
    {
        var time = TestData.Time();
        var tracker = new CooldownTracker(time);

        Assert.True(tracker.TryAcquire(1, "joke", Cooldown, out _));
        time.Advance(TimeSpan.FromSeconds(2));

        Assert.False(tracker.TryAcquire(1, "joke", Cooldown, out var retryAfter));
        Assert.Equal(TimeSpan.FromSeconds(3), retryAfter);
    }

    [Fact]
    public void Allowed_again_once_the_cooldown_passes()
    {
        var time = TestData.Time();
        var tracker = new CooldownTracker(time);
        tracker.TryAcquire(1, "joke", Cooldown, out _);

        time.Advance(Cooldown);

        Assert.True(tracker.TryAcquire(1, "joke", Cooldown, out var retryAfter));
        Assert.Equal(TimeSpan.Zero, retryAfter);
    }

    [Fact]
    public void Blocked_attempts_do_not_extend_the_cooldown()
    {
        var time = TestData.Time();
        var tracker = new CooldownTracker(time);
        tracker.TryAcquire(1, "joke", Cooldown, out _);

        time.Advance(TimeSpan.FromSeconds(4));
        tracker.TryAcquire(1, "joke", Cooldown, out _);
        time.Advance(TimeSpan.FromSeconds(1));

        Assert.True(tracker.TryAcquire(1, "joke", Cooldown, out _));
    }

    [Fact]
    public void Cooldowns_are_per_user_and_per_command()
    {
        var tracker = new CooldownTracker(TestData.Time());
        tracker.TryAcquire(1, "joke", Cooldown, out _);

        Assert.True(tracker.TryAcquire(2, "joke", Cooldown, out _));
        Assert.True(tracker.TryAcquire(1, "weather", Cooldown, out _));
    }

    [Fact]
    public void Zero_cooldown_never_blocks()
    {
        var tracker = new CooldownTracker(TestData.Time());

        Assert.True(tracker.TryAcquire(1, "joke", TimeSpan.Zero, out _));
        Assert.True(tracker.TryAcquire(1, "joke", TimeSpan.Zero, out _));
    }

    [Fact]
    public void Many_users_do_not_break_tracking()
    {
        var time = TestData.Time();
        var tracker = new CooldownTracker(time);
        for (ulong user = 0; user < 1_500; user++)
        {
            tracker.TryAcquire(user, "joke", Cooldown, out _);
        }

        Assert.False(tracker.TryAcquire(1_499, "joke", Cooldown, out _));
        time.Advance(Cooldown);
        Assert.True(tracker.TryAcquire(1_499, "joke", Cooldown, out _));
    }
}
