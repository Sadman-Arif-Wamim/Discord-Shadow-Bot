using System.Net;
using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

public sealed class WeatherClientTests
{
    private static StubHttpMessageHandler Api(string geocoding = CannedJson.Geocoding, string forecast = CannedJson.Forecast,
        HttpStatusCode forecastStatus = HttpStatusCode.OK) =>
        StubHttpMessageHandler.Route(uri => uri.Host.StartsWith("geocoding", StringComparison.Ordinal)
            ? StubHttpMessageHandler.JsonResponse(geocoding)
            : StubHttpMessageHandler.JsonResponse(forecast, forecastStatus));

    [Fact]
    public async Task Parses_location_current_and_daily()
    {
        var client = new WeatherClient(Api().CreateClient(WeatherClient.BaseAddress));

        var report = await client.GetWeatherAsync("London", WeatherUnits.Metric);

        Assert.NotNull(report);
        Assert.Equal(new WeatherLocation("London", "England", "United Kingdom", 51.50853, -0.12574), report.Location);
        Assert.Equal(new CurrentWeather("2026-12-02T17:45", 10.4, 7.9, 94, 16.6, 63), report.Current);
        Assert.Equal(3, report.Days.Count);
        Assert.Equal(new DailyForecast(new DateOnly(2026, 12, 3), 55, 11.1, 9.0), report.Days[1]);
        Assert.Equal(WeatherUnits.Metric, report.Units);
    }

    [Fact]
    public async Task Geocodes_then_requests_forecast_for_those_coordinates()
    {
        var handler = Api();
        var client = new WeatherClient(handler.CreateClient(WeatherClient.BaseAddress));

        await client.GetWeatherAsync("  São Paulo ", WeatherUnits.Metric);

        Assert.Equal(2, handler.RequestUris.Count);
        Assert.Equal("geocoding-api.open-meteo.com", handler.RequestUris[0].Host);
        Assert.Contains("name=S%C3%A3o%20Paulo&", handler.RequestUris[0].AbsoluteUri);
        Assert.Equal("api.open-meteo.com", handler.RequestUris[1].Host);
        Assert.Contains("latitude=51.50853&longitude=-0.12574", handler.RequestUris[1].Query);
        Assert.DoesNotContain("fahrenheit", handler.RequestUris[1].Query);
    }

    [Fact]
    public async Task Imperial_requests_fahrenheit_and_mph()
    {
        var handler = Api();
        var client = new WeatherClient(handler.CreateClient(WeatherClient.BaseAddress));

        var report = await client.GetWeatherAsync("London", WeatherUnits.Imperial);

        Assert.Contains("temperature_unit=fahrenheit", handler.RequestUris[1].Query);
        Assert.Contains("wind_speed_unit=mph", handler.RequestUris[1].Query);
        Assert.Equal(WeatherUnits.Imperial, report!.Units);
    }

    [Fact]
    public async Task Unknown_city_returns_null_without_forecast_call()
    {
        var handler = Api(geocoding: CannedJson.GeocodingNoResults);
        var client = new WeatherClient(handler.CreateClient(WeatherClient.BaseAddress));

        Assert.Null(await client.GetWeatherAsync("Xyzzyqqq", WeatherUnits.Metric));
        Assert.Single(handler.RequestUris);
    }

    [Fact]
    public async Task Blank_city_returns_null_without_calling_api()
    {
        var handler = Api();
        var client = new WeatherClient(handler.CreateClient(WeatherClient.BaseAddress));

        Assert.Null(await client.GetWeatherAsync("   ", WeatherUnits.Metric));
        Assert.Empty(handler.RequestUris);
    }

    [Fact]
    public async Task Forecast_server_error_throws()
    {
        var client = new WeatherClient(Api(forecast: "{}", forecastStatus: HttpStatusCode.BadGateway).CreateClient(WeatherClient.BaseAddress));

        var ex = await Assert.ThrowsAsync<ExternalApiException>(() => client.GetWeatherAsync("London", WeatherUnits.Metric));
        Assert.Equal("Open-Meteo", ex.ApiName);
    }

    [Fact]
    public async Task Forecast_without_current_block_throws()
    {
        var client = new WeatherClient(Api(forecast: """{"latitude":51.5}""").CreateClient(WeatherClient.BaseAddress));

        await Assert.ThrowsAsync<ExternalApiException>(() => client.GetWeatherAsync("London", WeatherUnits.Metric));
    }

    [Fact]
    public async Task Ragged_daily_arrays_use_the_shortest_length()
    {
        const string forecast = """
            {"current":{"time":"t","temperature_2m":1,"apparent_temperature":1,"relative_humidity_2m":1,"wind_speed_10m":1,"weather_code":0},
             "daily":{"time":["2026-12-02","2026-12-03"],"weather_code":[0],"temperature_2m_max":[1,2],"temperature_2m_min":[0,1]}}
            """;
        var client = new WeatherClient(Api(forecast: forecast).CreateClient(WeatherClient.BaseAddress));

        var report = await client.GetWeatherAsync("London", WeatherUnits.Metric);

        Assert.Single(report!.Days);
    }
}
