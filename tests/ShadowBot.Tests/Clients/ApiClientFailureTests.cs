using System.Net;
using Polly.CircuitBreaker;
using Polly.Timeout;
using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

/// <summary>
/// Every API client must turn every kind of failure into an ExternalApiException that names
/// the API, so the bot can show a friendly message and log the details.
/// </summary>
public sealed class ApiClientFailureTests
{
    public static TheoryData<string> Clients => ["joke", "bored", "zip", "weather", "trivia", "quote"];

    public static TheoryData<string, string> ClientsAndFailures
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var client in new[] { "joke", "bored", "zip", "weather", "trivia", "quote" })
            {
                foreach (var failure in new[] { "500", "503", "timeout", "polly-timeout", "circuit-open", "network", "empty-body", "malformed", "json-null", "html" })
                {
                    data.Add(client, failure);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ClientsAndFailures))]
    public async Task Failures_become_ExternalApiException(string client, string failure)
    {
        var handler = Failure(failure);
        var (call, apiName) = Invoke(client, handler);

        var ex = await Assert.ThrowsAsync<ExternalApiException>(call);

        Assert.Equal(apiName, ex.ApiName);
        Assert.False(ex.IsRateLimited);
    }

    [Theory]
    [MemberData(nameof(Clients))]
    public async Task Http_429_is_reported_as_rate_limited(string client)
    {
        var (call, _) = Invoke(client, StubHttpMessageHandler.Status(HttpStatusCode.TooManyRequests));

        var ex = await Assert.ThrowsAsync<ExternalApiException>(call);

        Assert.True(ex.IsRateLimited);
    }

    [Theory]
    [MemberData(nameof(Clients))]
    public async Task Caller_cancellation_is_not_wrapped(string client)
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var handler = new StubHttpMessageHandler((_, ct) => Task.FromCanceled<HttpResponseMessage>(ct));
        var (call, _) = Invoke(client, handler, cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(call);
    }

    private static StubHttpMessageHandler Failure(string kind) => kind switch
    {
        "500" => StubHttpMessageHandler.Status(HttpStatusCode.InternalServerError, "oops"),
        "503" => StubHttpMessageHandler.Status(HttpStatusCode.ServiceUnavailable),
        "timeout" => StubHttpMessageHandler.Throws(new TaskCanceledException("HttpClient.Timeout", new TimeoutException())),
        "polly-timeout" => StubHttpMessageHandler.Throws(new TimeoutRejectedException()),
        "circuit-open" => StubHttpMessageHandler.Throws(new BrokenCircuitException()),
        "network" => StubHttpMessageHandler.Throws(new HttpRequestException("No such host is known.")),
        "empty-body" => StubHttpMessageHandler.Json(""),
        "malformed" => StubHttpMessageHandler.Json("{\"activity\": "),
        "json-null" => StubHttpMessageHandler.Json("null"),
        "html" => StubHttpMessageHandler.Json("<html>Bad gateway</html>"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static (Func<Task> Call, string ApiName) Invoke(string client, StubHttpMessageHandler handler, CancellationToken ct = default)
    {
        switch (client)
        {
            case "joke":
                var joke = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));
                return (() => joke.GetRandomJokeAsync(ct), joke.ApiName);
            case "bored":
                var bored = new BoredClient(handler.CreateClient(BoredClient.BaseAddress));
                return (() => bored.GetRandomActivityAsync(ct), bored.ApiName);
            case "zip":
                var zip = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));
                return (() => zip.LookupAsync("us", "90210", ct), zip.ApiName);
            case "weather":
                var weather = new WeatherClient(handler.CreateClient(WeatherClient.BaseAddress));
                return (() => weather.GetWeatherAsync("London", WeatherUnits.Metric, ct), weather.ApiName);
            case "trivia":
                var trivia = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));
                return (() => trivia.GetQuestionAsync(cancellationToken: ct), trivia.ApiName);
            case "quote":
                var quote = new QuoteClient(handler.CreateClient(QuoteClient.BaseAddress));
                return (() => quote.GetRandomQuoteAsync(ct), quote.ApiName);
            default:
                throw new ArgumentOutOfRangeException(nameof(client));
        }
    }
}
