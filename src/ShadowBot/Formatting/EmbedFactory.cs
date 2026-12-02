using Discord;

namespace ShadowBot.Formatting;

/// <summary>Creates embeds with the bot's shared look: brand color, footer and timestamp.</summary>
public sealed class EmbedFactory(TimeProvider timeProvider)
{
    public static readonly Color BrandColor = new(0x7C3AED);
    public static readonly Color ErrorColor = new(0xED4245);
    public const string FooterText = "Shadow Bot";

    public EmbedBuilder Create(string? title = null, string? description = null)
    {
        var builder = new EmbedBuilder()
            .WithColor(BrandColor)
            .WithFooter(FooterText)
            .WithTimestamp(timeProvider.GetUtcNow());

        if (title is not null) builder.WithTitle(title);
        if (description is not null) builder.WithDescription(description);
        return builder;
    }

    /// <summary>A short, friendly error. Never contains exception details.</summary>
    public Embed Error(string message) =>
        Create("⚠️ That didn't work", message).WithColor(ErrorColor).Build();
}
