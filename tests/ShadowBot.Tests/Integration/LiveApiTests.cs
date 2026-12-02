using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ShadowBot.Clients;
using ShadowBot.Tests.Infrastructure;

namespace ShadowBot.Tests.Integration;

/// <summary>
/// Smoke tests that call each real public API once, through the real DI wiring and
/// resilience pipeline, to prove the endpoint and our parsing still work.
/// They need the network, so CI skips them: dotnet test --filter "Category!=Integration".
/// </summary>
[Trait("Category", "Integration")]
public sealed class LiveApiTests : IDisposable
{
    private readonly IHost _host = CompositionTests.BuildValidHost();

    private T Client<T>() where T : notnull => _host.Services.GetRequiredService<T>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task JokeAPI_returns_a_joke()
    {
        var joke = await Client<JokeClient>().GetRandomJokeAsync(Ct);

        Assert.False(string.IsNullOrWhiteSpace(joke.Text));
        Assert.False(string.IsNullOrWhiteSpace(joke.Category));
    }

    [Fact]
    public async Task Bored_API_returns_an_activity()
    {
        var activity = await Client<BoredClient>().GetRandomActivityAsync(Ct);

        Assert.False(string.IsNullOrWhiteSpace(activity.Activity));
        Assert.True(activity.Participants >= 1);
    }

    [Fact]
    public async Task Zippopotam_finds_beverly_hills()
    {
        var lookup = await Client<ZipClient>().LookupAsync("us", "90210", Ct);

        Assert.NotNull(lookup);
        Assert.Contains(lookup.Places, p => p.Name == "Beverly Hills" && p.State == "California");
    }

    [Fact]
    public async Task Zippopotam_unknown_code_returns_null()
    {
        Assert.Null(await Client<ZipClient>().LookupAsync("us", "00000", Ct));
    }

    [Fact]
    public async Task Open_Meteo_returns_weather_for_london()
    {
        var report = await Client<WeatherClient>().GetWeatherAsync("London", WeatherUnits.Metric, Ct);

        Assert.NotNull(report);
        Assert.Equal("London", report.Location.Name);
        Assert.Equal("United Kingdom", report.Location.Country);
        Assert.InRange(report.Current.Temperature, -40, 50);
        Assert.Equal(WeatherClient.ForecastDays, report.Days.Count);
    }

    [Fact]
    public async Task Open_Meteo_unknown_city_returns_null()
    {
        Assert.Null(await Client<WeatherClient>().GetWeatherAsync("Xyzzyqqqvvv", WeatherUnits.Metric, Ct));
    }

    [Fact]
    public async Task Open_Trivia_DB_returns_a_question()
    {
        var question = await Client<TriviaClient>().GetQuestionAsync(TriviaCategory.GeneralKnowledge, TriviaDifficulty.Easy, Ct);

        Assert.NotNull(question);
        Assert.False(string.IsNullOrWhiteSpace(question.Question));
        Assert.DoesNotContain("%20", question.Question);
        Assert.NotEmpty(question.IncorrectAnswers);
    }

    [Fact]
    public async Task DummyJSON_returns_a_quote()
    {
        var quote = await Client<QuoteClient>().GetRandomQuoteAsync(Ct);

        Assert.False(string.IsNullOrWhiteSpace(quote.Text));
        Assert.False(string.IsNullOrWhiteSpace(quote.Author));
    }
}
