namespace ShadowBot.Clients;

/// <summary>An activity suggestion. Price is a 0–1 score.</summary>
public sealed record BoredActivity(string Activity, string Type, int Participants, double Price, string? Link);

/// <summary>Client for the Bored API (https://www.boredapi.com).</summary>
public sealed class BoredClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://www.boredapi.com/");

    public override string ApiName => "the Bored API";

    public async Task<BoredActivity> GetRandomActivityAsync(CancellationToken cancellationToken = default)
    {
        var dto = await GetJsonAsync<ActivityDto>("api/activity", cancellationToken);
        if (string.IsNullOrWhiteSpace(dto?.Activity))
        {
            throw InvalidResponse("response had no activity");
        }

        return new BoredActivity(dto.Activity, dto.Type ?? "", Math.Max(1, dto.Participants), dto.Price, dto.Link);
    }

    private sealed record ActivityDto(string? Activity, string? Type, int Participants, double Price, string? Link);
}
