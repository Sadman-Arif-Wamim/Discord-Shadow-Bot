using ShadowBot.Formatting;
using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Formatting;

public sealed class GeneralRepliesTests
{
    private readonly GeneralReplies _replies = new(TestData.Embeds());

    [Fact]
    public void Help_lists_commands_with_required_and_optional_options()
    {
        var commands = new List<CommandSummary>
        {
            new("ping", "Check latency", []),
            new("weather", "Show the weather", [new("city", "City", true), new("units", "Units", false)]),
        };

        var embed = _replies.Help(commands);

        Assert.Equal("📖 Commands", embed.Title);
        var lines = embed.Description.ReplaceLineEndings("\n").Split('\n');
        Assert.Equal("**/ping** — Check latency", lines[0]);
        Assert.Equal("**/weather** `city` `[units]` — Show the weather", lines[1]);
        Assert.EndsWith("Options in `[brackets]` are optional.", embed.Description);
    }

    [Fact]
    public void Ping_shows_latency()
    {
        Assert.Equal("Gateway latency: **42 ms**", _replies.Ping(42).Description);
    }

    [Fact]
    public void Ping_before_first_heartbeat_says_so()
    {
        Assert.Contains("hasn't been measured yet", _replies.Ping(0).Description);
    }

    [Fact]
    public void About_shows_version_uptime_servers_runtime_library_and_link()
    {
        var info = new AboutInfo("1.0.0", TimeSpan.FromMinutes(90), 3, ".NET 10.0.0", "3.20.2", "https://github.com/example/repo");

        var embed = _replies.About(info);

        Assert.Equal("https://github.com/example/repo", embed.Url);
        Assert.Equal(
            ["Version", "Uptime", "Servers", "Runtime", "Library", "Source"],
            embed.Fields.Select(f => f.Name));
        Assert.Equal(
            ["1.0.0", "1h 30m", "3", ".NET 10.0.0", "Discord.Net 3.20.2", "[GitHub](https://github.com/example/repo)"],
            embed.Fields.Select(f => f.Value));
    }

    [Fact]
    public void Greeting_is_a_branded_embed()
    {
        var embed = _replies.Greeting("Hi! <@1>");

        Assert.Equal("Hi! <@1>", embed.Description);
        Assert.Equal(EmbedFactory.BrandColor, embed.Color);
    }
}
