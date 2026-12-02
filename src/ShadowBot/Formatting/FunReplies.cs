using System.Globalization;
using Discord;
using ShadowBot.Clients;

namespace ShadowBot.Formatting;

public sealed class FunReplies(EmbedFactory embeds)
{
    /// <summary>Two-part jokes hide the punchline behind a spoiler.</summary>
    public Embed Joke(Joke joke)
    {
        var text = joke.Punchline is null ? joke.Text : $"{joke.Text}\n\n||{joke.Punchline}||";
        return embeds.Create($"😂 {joke.Category} joke", text).Build();
    }

    public Embed Activity(BoredActivity activity)
    {
        var builder = embeds.Create("🎯 Try this", activity.Activity)
            .AddField("Type", Capitalize(activity.Type), inline: true)
            .AddField("People", activity.Participants.ToString(CultureInfo.InvariantCulture), inline: true)
            .AddField("Cost", DescribePrice(activity.Price), inline: true);

        if (Uri.TryCreate(activity.Link, UriKind.Absolute, out var link))
        {
            builder.WithUrl(link.ToString());
        }

        return builder.Build();
    }

    public Embed Quote(Quote quote) =>
        embeds.Create("✨ Inspiration", $"> {quote.Text}\n\n— **{quote.Author}**").Build();

    /// <summary>Turns the API's 0–1 price score into a short label.</summary>
    public static string DescribePrice(double price) => price switch
    {
        <= 0 => "Free",
        < 0.3 => "$",
        < 0.6 => "$$",
        _ => "$$$",
    };

    private static string Capitalize(string value) =>
        string.IsNullOrEmpty(value) ? "Other" : char.ToUpperInvariant(value[0]) + value[1..];
}
