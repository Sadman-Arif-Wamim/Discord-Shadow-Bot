using System.Globalization;
using System.Text;
using Discord;
using ShadowBot.Clients;
using ShadowBot.Services;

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

    public Embed Weather(WeatherReport report)
    {
        var (temperatureUnit, speedUnit) = report.Units == WeatherUnits.Imperial ? ("°F", "mph") : ("°C", "km/h");
        var (description, emoji) = WeatherCodes.Describe(report.Current.WeatherCode);
        var current = report.Current;

        var builder = embeds.Create($"{emoji} Weather in {DescribeLocation(report.Location)}", description)
            .AddField("Temperature", $"{Round(current.Temperature)}{temperatureUnit} (feels like {Round(current.FeelsLike)}{temperatureUnit})", inline: true)
            .AddField("Humidity", $"{current.Humidity}%", inline: true)
            .AddField("Wind", $"{Round(current.WindSpeed)} {speedUnit}", inline: true);

        if (report.Days.Count > 0)
        {
            var forecast = new StringBuilder();
            foreach (var day in report.Days)
            {
                var (dayDescription, dayEmoji) = WeatherCodes.Describe(day.WeatherCode);
                forecast.Append(day.Date.ToString("ddd d MMM", CultureInfo.InvariantCulture))
                    .Append(": ").Append(dayEmoji).Append(' ').Append(dayDescription)
                    .Append(", ").Append(Round(day.Low)).Append('–').Append(Round(day.High)).AppendLine(temperatureUnit);
            }

            builder.AddField($"Next {report.Days.Count} days", forecast.ToString());
        }

        return builder.Build();
    }

    public Embed CityNotFound(string city) =>
        embeds.Create("🌍 City not found",
            $"I couldn't find a place called `{city}`. Check the spelling, or try a nearby larger city.").Build();

    public static string DescribeLocation(WeatherLocation location) =>
        string.Join(", ", new[] { location.Name, location.Region, location.Country }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Distinct(StringComparer.OrdinalIgnoreCase));

    // Cast to int so values like -0.3 show as "0", not "-0".
    private static string Round(double value) => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
}
