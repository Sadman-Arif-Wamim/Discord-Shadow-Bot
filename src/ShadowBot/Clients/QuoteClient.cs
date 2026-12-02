namespace ShadowBot.Clients;

public sealed record Quote(string Text, string Author);

/// <summary>
/// Client for the DummyJSON quotes endpoint (https://dummyjson.com/docs/quotes): a keyless
/// collection of famous quotes. Picked over ZenQuotes, which timed out on most requests in testing.
/// </summary>
public sealed class QuoteClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://dummyjson.com/");

    public override string ApiName => "the quotes service";

    public async Task<Quote> GetRandomQuoteAsync(CancellationToken cancellationToken = default)
    {
        var dto = await GetJsonAsync<QuoteDto>("quotes/random", cancellationToken);
        if (string.IsNullOrWhiteSpace(dto?.Quote))
        {
            throw InvalidResponse("response had no quote");
        }

        return new Quote(dto.Quote.Trim(), string.IsNullOrWhiteSpace(dto.Author) ? "Unknown" : dto.Author.Trim());
    }

    private sealed record QuoteDto(string? Quote, string? Author);
}
