namespace ShadowBot.Tests.Helpers;

/// <summary>Real response bodies captured from each API, trimmed to the fields we use.</summary>
public static class CannedJson
{
    public const string JokeSingle = """
        {"error":false,"category":"Programming","type":"single","joke":"I've got a really good UDP joke to tell you but I don't know if you'll get it.","flags":{"nsfw":false},"safe":true,"id":0,"lang":"en"}
        """;

    public const string JokeTwoPart = """
        {"error":false,"category":"Pun","type":"twopart","setup":"Why should you never talk to pi?","delivery":"Because it will go on forever.","safe":true,"id":317,"lang":"en"}
        """;

    public const string JokeError = """
        {"error":true,"internalError":false,"code":106,"message":"No matching joke found"}
        """;

    public const string Bored = """
        {"activity":"Take a spontaneous road trip with some friends","type":"social","participants":4,"price":0.2,"link":"","key":"2085321","accessibility":0.3}
        """;

    public const string Zip = """
        {"post code": "90210", "country": "United States", "country abbreviation": "US", "places": [{"place name": "Beverly Hills", "longitude": "-118.4065", "state": "California", "state abbreviation": "CA", "latitude": "34.0901"}]}
        """;

    public const string ZipMultiple = """
        {"post code": "10115", "country": "Germany", "country abbreviation": "DE", "places": [
          {"place name": "Berlin", "longitude": "13.3872", "state": "Berlin", "state abbreviation": "BE", "latitude": "52.5323"},
          {"place name": "Berlin Mitte", "longitude": "13.3872", "state": "Berlin", "state abbreviation": "BE", "latitude": "52.5323"}]}
        """;

    public const string Geocoding = """
        {"results":[{"id":2643743,"name":"London","latitude":51.50853,"longitude":-0.12574,"country_code":"GB","timezone":"Europe/London","country":"United Kingdom","admin1":"England"}],"generationtime_ms":0.15}
        """;

    public const string GeocodingNoResults = """
        {"generationtime_ms":0.12814999}
        """;

    public const string Forecast = """
        {"latitude":51.49,"longitude":-0.13,"timezone":"Europe/London",
         "current":{"time":"2026-12-02T17:45","interval":900,"temperature_2m":10.4,"apparent_temperature":7.9,"relative_humidity_2m":94,"wind_speed_10m":16.6,"weather_code":63},
         "daily":{"time":["2026-12-02","2026-12-03","2026-12-04"],"weather_code":[63,55,3],"temperature_2m_max":[13.5,11.1,11.6],"temperature_2m_min":[9.0,9.0,9.1]}}
        """;

    public const string TriviaMultiple = """
        {"response_code":0,"results":[{"type":"multiple","difficulty":"easy","category":"Science%3A%20Computers","question":"Which%20computer%20language%20would%20you%20associate%20Django%20framework%20with%3F","correct_answer":"Python","incorrect_answers":["C%23","C%2B%2B","Java"]}]}
        """;

    public const string TriviaBoolean = """
        {"response_code":0,"results":[{"type":"boolean","difficulty":"hard","category":"General%20Knowledge","question":"In%20Scandinavian%20languages%2C%20the%20letter%20%C3%85%20means%20river.","correct_answer":"True","incorrect_answers":["False"]}]}
        """;

    public const string TriviaNoResults = """{"response_code":1,"results":[]}""";

    public const string TriviaRateLimited = """{"response_code":5,"results":[]}""";

    public const string TriviaInvalidParameter = """{"response_code":2,"results":[]}""";

    public const string Quote = """
        {"id":1448,"quote":"When proven wrong, the wise man will correct himself and the ignorant will keep arguing.","author":"Ali ibn Abi Talib (R.A)"}
        """;
}
