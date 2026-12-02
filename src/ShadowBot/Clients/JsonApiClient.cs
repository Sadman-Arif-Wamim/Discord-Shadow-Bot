using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShadowBot.Clients;

/// <summary>Base class for typed HTTP clients that call a JSON API.</summary>
public abstract class JsonApiClient(HttpClient http)
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>GETs <paramref name="relativeUri"/> and deserializes the body. Returns null on 404.</summary>
    protected async Task<T?> GetJsonAsync<T>(string relativeUri, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await http.GetAsync(relativeUri, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }
}
