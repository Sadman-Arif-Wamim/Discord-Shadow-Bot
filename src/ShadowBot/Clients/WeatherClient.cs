using System.Globalization;
using System.Text.Json.Serialization;
using Discord.Interactions;

namespace ShadowBot.Clients;

public enum WeatherUnits
{
    [ChoiceDisplay("Metric (°C, km/h)")]
    Metric,

    [ChoiceDisplay("Imperial (°F, mph)")]
    Imperial,
}

public sealed record WeatherLocation(string Name, string? Region, string? Country, double Latitude, double Longitude);

public sealed record CurrentWeather(string LocalTime, double Temperature, double FeelsLike, int Humidity, double WindSpeed, int WeatherCode);

public sealed record DailyForecast(DateOnly Date, int WeatherCode, double High, double Low);

public sealed record WeatherReport(WeatherLocation Location, CurrentWeather Current, IReadOnlyList<DailyForecast> Days, WeatherUnits Units);

/// <summary>Client for Open-Meteo (https://open-meteo.com): geocoding plus forecast, no key needed.</summary>
public sealed class WeatherClient(HttpClient http) : JsonApiClient(http)
{
    public const int ForecastDays = 3;

    public static Uri BaseAddress { get; } = new("https://api.open-meteo.com/");

    public static Uri GeocodingAddress { get; } = new("https://geocoding-api.open-meteo.com/");

    public override string ApiName => "Open-Meteo";

    /// <summary>Gets current conditions and a short forecast. Returns null when the city isn't found.</summary>
    public async Task<WeatherReport?> GetWeatherAsync(string city, WeatherUnits units, CancellationToken cancellationToken = default)
    {
        city = city.Trim();
        if (city.Length == 0)
        {
            return null;
        }

        var location = await FindCityAsync(city, cancellationToken);
        if (location is null)
        {
            return null;
        }

        var imperial = units == WeatherUnits.Imperial;
        var forecastUri =
            $"v1/forecast?latitude={Invariant(location.Latitude)}&longitude={Invariant(location.Longitude)}" +
            "&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min" +
            $"&timezone=auto&forecast_days={ForecastDays}" +
            (imperial ? "&temperature_unit=fahrenheit&wind_speed_unit=mph" : "");

        var forecast = await GetJsonAsync<ForecastDto>(forecastUri, cancellationToken);
        if (forecast?.Current is not { } current)
        {
            throw InvalidResponse("forecast had no current conditions");
        }

        return new WeatherReport(
            location,
            new CurrentWeather(current.Time ?? "", current.Temperature, current.ApparentTemperature,
                current.RelativeHumidity, current.WindSpeed, current.WeatherCode),
            ToDays(forecast.Daily),
            units);
    }

    private async Task<WeatherLocation?> FindCityAsync(string city, CancellationToken cancellationToken)
    {
        var uri = new Uri(GeocodingAddress, $"v1/search?name={Uri.EscapeDataString(city)}&count=1&language=en&format=json");
        var result = await GetJsonAsync<GeocodingDto>(uri.ToString(), cancellationToken);
        var match = result?.Results?.FirstOrDefault();
        return match?.Name is null
            ? null
            : new WeatherLocation(match.Name, match.Admin1, match.Country, match.Latitude, match.Longitude);
    }

    private static List<DailyForecast> ToDays(DailyDto? daily)
    {
        if (daily?.Time is null || daily.WeatherCode is null || daily.High is null || daily.Low is null)
        {
            return [];
        }

        var count = new[] { daily.Time.Count, daily.WeatherCode.Count, daily.High.Count, daily.Low.Count }.Min();
        var days = new List<DailyForecast>(count);
        for (var i = 0; i < count; i++)
        {
            if (DateOnly.TryParseExact(daily.Time[i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                days.Add(new DailyForecast(date, daily.WeatherCode[i], daily.High[i], daily.Low[i]));
            }
        }

        return days;
    }

    private static string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);

    private sealed record GeocodingDto(List<GeoResultDto>? Results);

    private sealed record GeoResultDto(string? Name, double Latitude, double Longitude, string? Country, string? Admin1);

    private sealed record ForecastDto(CurrentDto? Current, DailyDto? Daily);

    private sealed record CurrentDto(
        string? Time,
        [property: JsonPropertyName("temperature_2m")] double Temperature,
        [property: JsonPropertyName("apparent_temperature")] double ApparentTemperature,
        [property: JsonPropertyName("relative_humidity_2m")] int RelativeHumidity,
        [property: JsonPropertyName("wind_speed_10m")] double WindSpeed,
        [property: JsonPropertyName("weather_code")] int WeatherCode);

    private sealed record DailyDto(
        List<string>? Time,
        [property: JsonPropertyName("weather_code")] List<int>? WeatherCode,
        [property: JsonPropertyName("temperature_2m_max")] List<double>? High,
        [property: JsonPropertyName("temperature_2m_min")] List<double>? Low);
}
