namespace ShadowBot.Clients;

/// <summary>An activity suggestion. Price and accessibility are 0–1 scores.</summary>
public sealed record BoredActivity(string Activity, string Type, int Participants, double Price, double Accessibility, string? Link);

/// <summary>Client for the Bored API (https://www.boredapi.com).</summary>
public sealed class BoredClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://www.boredapi.com/");

    public async Task<BoredActivity> GetRandomActivityAsync(CancellationToken cancellationToken = default) =>
        await GetJsonAsync<BoredActivity>("api/activity", cancellationToken)
        ?? throw new InvalidOperationException("Bored API returned no activity.");
}
