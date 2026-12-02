namespace ShadowBot.Clients;

/// <summary>A joke. <see cref="Punchline"/> is set for two-part jokes.</summary>
public sealed record Joke(string Category, string Text, string? Punchline);

/// <summary>Client for JokeAPI (https://jokeapi.dev). Safe mode only.</summary>
public sealed class JokeClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://v2.jokeapi.dev/");

    public override string ApiName => "JokeAPI";

    public async Task<Joke> GetRandomJokeAsync(CancellationToken cancellationToken = default)
    {
        var dto = await GetJsonAsync<JokeDto>("joke/Any?safe-mode", cancellationToken);
        if (dto is null || dto.Error)
        {
            throw InvalidResponse("API reported an error");
        }

        var joke = dto.Type == "twopart"
            ? new Joke(dto.Category ?? "Misc", dto.Setup ?? "", dto.Delivery)
            : new Joke(dto.Category ?? "Misc", dto.Joke ?? "", null);

        return string.IsNullOrWhiteSpace(joke.Text) ? throw InvalidResponse("joke had no text") : joke;
    }

    private sealed record JokeDto(bool Error, string? Category, string? Type, string? Joke, string? Setup, string? Delivery);
}
