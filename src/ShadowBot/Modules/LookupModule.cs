using Discord.Interactions;
using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Infrastructure;

namespace ShadowBot.Modules;

public sealed class LookupModule(
    ZipClient zips,
    WeatherClient weather,
    LookupReplies replies) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("zip", "Look up a postal code")]
    [UserCooldown]
    public async Task ZipAsync(
        [Summary("country", "Two-letter country code, like US, GB or DE"), MinLength(2), MaxLength(2)] string country,
        [Summary("code", "The postal or ZIP code"), MinLength(1), MaxLength(10)] string code)
    {
        await DeferAsync();
        var lookup = await zips.LookupAsync(country, code);
        await FollowupAsync(embed: lookup is null ? replies.ZipNotFound(country, code) : replies.Zip(lookup));
    }

    [SlashCommand("weather", "Current weather and a 3-day forecast for a city")]
    [UserCooldown]
    public async Task WeatherAsync(
        [Summary("city", "City name, like London or Tokyo"), MinLength(2), MaxLength(100)] string city,
        [Summary("units", "Metric (°C, km/h) or imperial (°F, mph)")] WeatherUnits units = WeatherUnits.Metric)
    {
        await DeferAsync();
        var report = await weather.GetWeatherAsync(city, units);
        await FollowupAsync(embed: report is null ? replies.CityNotFound(city) : replies.Weather(report));
    }
}
