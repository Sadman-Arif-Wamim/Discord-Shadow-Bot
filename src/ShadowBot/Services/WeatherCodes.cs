namespace ShadowBot.Services;

/// <summary>Plain-English text and an emoji for WMO weather codes, as used by Open-Meteo.</summary>
public static class WeatherCodes
{
    public static (string Description, string Emoji) Describe(int code) => code switch
    {
        0 => ("Clear sky", "☀️"),
        1 => ("Mainly clear", "🌤️"),
        2 => ("Partly cloudy", "⛅"),
        3 => ("Overcast", "☁️"),
        45 or 48 => ("Fog", "🌫️"),
        51 => ("Light drizzle", "🌦️"),
        53 => ("Drizzle", "🌦️"),
        55 => ("Heavy drizzle", "🌦️"),
        56 or 57 => ("Freezing drizzle", "🌧️"),
        61 => ("Light rain", "🌧️"),
        63 => ("Rain", "🌧️"),
        65 => ("Heavy rain", "🌧️"),
        66 or 67 => ("Freezing rain", "🌧️"),
        71 => ("Light snow", "🌨️"),
        73 => ("Snow", "🌨️"),
        75 => ("Heavy snow", "❄️"),
        77 => ("Snow grains", "🌨️"),
        80 => ("Light showers", "🌦️"),
        81 => ("Showers", "🌧️"),
        82 => ("Violent showers", "⛈️"),
        85 or 86 => ("Snow showers", "🌨️"),
        95 => ("Thunderstorm", "⛈️"),
        96 or 99 => ("Thunderstorm with hail", "⛈️"),
        _ => ("Unknown conditions", "🌡️"),
    };
}
