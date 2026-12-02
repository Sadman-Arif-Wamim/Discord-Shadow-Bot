using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Services;

public sealed class GreetingServiceTests
{
    [Fact]
    public void Hello_picks_a_greeting_and_mentions_the_user()
    {
        var message = new GreetingService(new Random(7)).Hello("<@1>");

        Assert.EndsWith(" <@1>", message);
        Assert.Contains(GreetingService.Greetings, g => message == $"{g} <@1>");
    }

    [Fact]
    public void Goodbye_picks_a_farewell_and_mentions_the_user()
    {
        var message = new GreetingService(new Random(7)).Goodbye("<@1>");

        Assert.Contains(GreetingService.Farewells, f => message == $"{f} <@1>");
    }

    [Fact]
    public void Every_line_is_a_full_sentence()
    {
        Assert.All(GreetingService.Greetings.Concat(GreetingService.Farewells),
            line => Assert.Matches("^[A-Z].*[.!?]$", line));
    }
}

public sealed class WeatherCodesTests
{
    [Theory]
    [InlineData(0, "Clear sky", "☀️")]
    [InlineData(3, "Overcast", "☁️")]
    [InlineData(48, "Fog", "🌫️")]
    [InlineData(63, "Rain", "🌧️")]
    [InlineData(75, "Heavy snow", "❄️")]
    [InlineData(99, "Thunderstorm with hail", "⛈️")]
    [InlineData(1234, "Unknown conditions", "🌡️")]
    public void Describes_wmo_codes(int code, string description, string emoji)
    {
        Assert.Equal((description, emoji), WeatherCodes.Describe(code));
    }
}

public sealed class BotInfoTests
{
    [Fact]
    public void Uptime_counts_from_construction()
    {
        var time = TestData.Time();
        var info = new BotInfo(time);

        time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(TestData.Now, info.StartedAt);
        Assert.Equal(TimeSpan.FromMinutes(5), info.Uptime);
    }

    [Fact]
    public void Version_has_no_build_metadata()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+", new BotInfo(TimeProvider.System).Version);
        Assert.DoesNotContain("+", new BotInfo(TimeProvider.System).Version);
    }

    [Theory]
    [InlineData(0, "0s")]
    [InlineData(42, "42s")]
    [InlineData(60, "1m")]
    [InlineData(3_660, "1h 1m")]
    [InlineData(90_061, "1d 1h 1m")]
    [InlineData(86_400, "1d 0h 0m")]
    public void Formats_uptime(int seconds, string expected)
    {
        Assert.Equal(expected, BotInfo.FormatUptime(TimeSpan.FromSeconds(seconds)));
    }
}
