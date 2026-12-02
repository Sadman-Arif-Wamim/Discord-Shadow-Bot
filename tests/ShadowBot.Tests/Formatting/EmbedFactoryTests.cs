using ShadowBot.Formatting;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Formatting;

public sealed class EmbedFactoryTests
{
    [Fact]
    public void Create_applies_brand_color_footer_and_timestamp()
    {
        var embed = TestData.Embeds().Create("Title", "Body").Build();

        Assert.Equal("Title", embed.Title);
        Assert.Equal("Body", embed.Description);
        Assert.Equal(EmbedFactory.BrandColor, embed.Color);
        Assert.Equal(EmbedFactory.FooterText, embed.Footer?.Text);
        Assert.Equal(TestData.Now, embed.Timestamp);
    }

    [Fact]
    public void Timestamp_follows_the_time_provider()
    {
        var time = TestData.Time();
        var factory = TestData.Embeds(time);
        time.Advance(TimeSpan.FromHours(2));

        Assert.Equal(TestData.Now.AddHours(2), factory.Create().Build().Timestamp);
    }

    [Fact]
    public void Error_uses_error_color_and_keeps_shared_footer()
    {
        var embed = TestData.Embeds().Error("Try again later.");

        Assert.Equal(EmbedFactory.ErrorColor, embed.Color);
        Assert.Equal("Try again later.", embed.Description);
        Assert.Equal(EmbedFactory.FooterText, embed.Footer?.Text);
        Assert.NotNull(embed.Timestamp);
    }
}
