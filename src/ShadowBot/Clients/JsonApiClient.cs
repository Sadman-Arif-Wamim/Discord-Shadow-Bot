using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Polly;

namespace ShadowBot.Clients;

/// <summary>
/// Base class for typed HTTP clients that call a JSON API. Every failure (error status,
/// timeout, network error, empty or malformed body) surfaces as <see cref="ExternalApiException"/>.
/// </summary>
public abstract class JsonApiClient(HttpClient http)
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Name shown to users when this API fails, e.g. "JokeAPI".</summary>
    public abstract string ApiName { get; }

    /// <summary>GETs <paramref name="relativeUri"/> and deserializes the JSON body.</summary>
    /// <param name="allowNotFound">Return null on 404 instead of throwing.</param>
    protected async Task<T?> GetJsonAsync<T>(string relativeUri, CancellationToken cancellationToken, bool allowNotFound = false)
        where T : class
    {
        try
        {
            using var response = await http.GetAsync(relativeUri, cancellationToken);

            if (allowNotFound && response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new ExternalApiException(ApiName, "rate limited (HTTP 429)", isRateLimited: true);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalApiException(ApiName, $"unexpected status HTTP {(int)response.StatusCode}");
            }

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
                ?? throw new ExternalApiException(ApiName, "empty response");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException or ExecutionRejectedException)
        {
            throw new ExternalApiException(ApiName, Describe(ex), ex);
        }
    }

    /// <summary>Creates an exception for a response that parsed but makes no sense.</summary>
    protected ExternalApiException InvalidResponse(string reason) => new(ApiName, reason);

    private static string Describe(Exception ex) => ex switch
    {
        OperationCanceledException or Polly.Timeout.TimeoutRejectedException => "request timed out",
        Polly.CircuitBreaker.BrokenCircuitException => "circuit open after repeated failures",
        JsonException => "response was not valid JSON",
        _ => "request failed",
    };
}
