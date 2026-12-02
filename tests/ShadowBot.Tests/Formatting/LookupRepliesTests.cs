using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Formatting;

public sealed class LookupRepliesTests
{
    private readonly LookupReplies _replies = new(TestData.Embeds());

    private static WeatherReport Report(WeatherUnits units = WeatherUnits.Metric) => new(
        new WeatherLocation("London", "England", "United Kingdom", 51.5, -0.12),
        new CurrentWeather("2026-12-02T17:45", 10.4, 7.6, 94, 16.6, 63),
        [new DailyForecast(new DateOnly(2026, 12, 2), 63, 13.5, 9.0), new DailyForecast(new DateOnly(2026, 12, 3), 0, 11.1, -0.3)],
        units);

    [Fact]
    public void Zip_lists_each_place()
    {
        var lookup = new ZipLookup("90210", "United States", "US", [new ZipPlace("Beverly Hills", "California", "34.0901", "-118.4065")]);

        var embed = _replies.Zip(lookup);

        Assert.Equal("📮 90210, United States", embed.Title);
        var field = Assert.Single(embed.Fields);
        Assert.Equal("Beverly Hills", field.Name);
        Assert.Equal("California\n34.0901, -118.4065", field.Value);
    }

    [Fact]
    public void Zip_caps_places_and_says_so()
    {
        var places = Enumerable.Range(1, 14).Select(i => new ZipPlace($"Place {i}", "", "0", "0")).ToList();

        var embed = _replies.Zip(new ZipLookup("1000", "Somewhere", "SW", places));

        Assert.Equal(LookupReplies.MaxPlaces, embed.Fields.Length);
        Assert.Equal("Showing 10 of 14 places.", embed.Description);
    }

    [Fact]
    public void Zip_not_found_is_friendly()
    {
        var embed = _replies.ZipNotFound("us", "00000");

        Assert.Contains("`00000` in `US`", embed.Description);
    }

    [Fact]
    public void Weather_metric_shows_celsius_and_kmh()
    {
        var embed = _replies.Weather(Report());

        Assert.Equal("🌧️ Weather in London, England, United Kingdom", embed.Title);
        Assert.Equal("Rain", embed.Description);
        Assert.Equal("10°C (feels like 8°C)", embed.Fields.Single(f => f.Name == "Temperature").Value);
        Assert.Equal("94%", embed.Fields.Single(f => f.Name == "Humidity").Value);
        Assert.Equal("17 km/h", embed.Fields.Single(f => f.Name == "Wind").Value);
    }

    [Fact]
    public void Weather_imperial_shows_fahrenheit_and_mph()
    {
        var embed = _replies.Weather(Report(WeatherUnits.Imperial));

        Assert.Equal("10°F (feels like 8°F)", embed.Fields.Single(f => f.Name == "Temperature").Value);
        Assert.Equal("17 mph", embed.Fields.Single(f => f.Name == "Wind").Value);
    }

    [Fact]
    public void Weather_forecast_lists_each_day_without_negative_zero()
    {
        var embed = _replies.Weather(Report());

        var forecast = embed.Fields.Single(f => f.Name == "Next 2 days").Value;
        Assert.Equal("Wed 2 Dec: 🌧️ Rain, 9–14°C\nThu 3 Dec: ☀️ Clear sky, 0–11°C\n", forecast.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Weather_without_days_has_no_forecast_field()
    {
        var embed = _replies.Weather(Report() with { Days = [] });

        Assert.DoesNotContain(embed.Fields, f => f.Name.StartsWith("Next", StringComparison.Ordinal));
    }

    [Fact]
    public void Location_skips_missing_and_duplicate_parts()
    {
        Assert.Equal("Singapore", LookupReplies.DescribeLocation(new WeatherLocation("Singapore", null, "Singapore", 1, 1)));
    }

    [Fact]
    public void City_not_found_is_friendly()
    {
        Assert.Contains("`Atlantis`", _replies.CityNotFound("Atlantis").Description);
    }
}
