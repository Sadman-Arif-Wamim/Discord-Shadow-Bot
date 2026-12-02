using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Formatting;

public sealed class FunRepliesTests
{
    private readonly FunReplies _replies = new(TestData.Embeds());

    [Fact]
    public void Single_joke_shows_text_only()
    {
        var embed = _replies.Joke(new Joke("Programming", "A UDP joke.", null));

        Assert.Equal("😂 Programming joke", embed.Title);
        Assert.Equal("A UDP joke.", embed.Description);
    }

    [Fact]
    public void Two_part_joke_hides_punchline_in_spoiler()
    {
        var embed = _replies.Joke(new Joke("Pun", "Why never talk to pi?", "It goes on forever."));

        Assert.Equal("Why never talk to pi?\n\n||It goes on forever.||", embed.Description);
    }

    [Fact]
    public void Activity_shows_type_people_and_cost()
    {
        var embed = _replies.Activity(new BoredActivity("Learn to juggle", "recreational", 1, 0, null));

        Assert.Equal("Learn to juggle", embed.Description);
        Assert.Equal(["Type", "People", "Cost"], embed.Fields.Select(f => f.Name));
        Assert.Equal(["Recreational", "1", "Free"], embed.Fields.Select(f => f.Value));
        Assert.Null(embed.Url);
    }

    [Fact]
    public void Activity_link_becomes_embed_url()
    {
        var embed = _replies.Activity(new BoredActivity("Read docs", "education", 1, 0.1, "https://learn.microsoft.com/"));

        Assert.Equal("https://learn.microsoft.com/", embed.Url);
    }

    [Theory]
    [InlineData(0.0, "Free")]
    [InlineData(0.1, "$")]
    [InlineData(0.4, "$$")]
    [InlineData(0.8, "$$$")]
    public void Price_labels(double price, string expected) => Assert.Equal(expected, FunReplies.DescribePrice(price));

    [Fact]
    public void Quote_shows_text_and_author()
    {
        var embed = _replies.Quote(new Quote("Stay hungry.", "Steve Jobs"));

        Assert.Equal("✨ Inspiration", embed.Title);
        Assert.Equal("> Stay hungry.\n\n— **Steve Jobs**", embed.Description);
    }
}
