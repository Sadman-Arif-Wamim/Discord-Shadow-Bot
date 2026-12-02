using Discord;
using ShadowBot.Clients;

namespace ShadowBot.Formatting;

public sealed class LookupReplies(EmbedFactory embeds)
{
    public const int MaxPlaces = 10;

    public Embed Zip(ZipLookup lookup)
    {
        var builder = embeds.Create($"📮 {lookup.PostCode}, {lookup.Country}");
        foreach (var place in lookup.Places.Take(MaxPlaces))
        {
            var state = string.IsNullOrWhiteSpace(place.State) ? "" : $"{place.State}\n";
            builder.AddField(place.Name, $"{state}{place.Latitude}, {place.Longitude}", inline: true);
        }

        if (lookup.Places.Count > MaxPlaces)
        {
            builder.WithDescription($"Showing {MaxPlaces} of {lookup.Places.Count} places.");
        }

        return builder.Build();
    }

    public Embed ZipNotFound(string countryCode, string postCode) =>
        embeds.Create("📮 Not found",
            $"I couldn't find postal code `{postCode}` in `{countryCode.ToUpperInvariant()}`. " +
            "Check the two-letter country code (like `US`, `GB` or `DE`) and the code itself.").Build();
}
