using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ShadowBot.Clients;

public sealed record ZipPlace(string Name, string State, string Latitude, string Longitude);

public sealed record ZipLookup(string PostCode, string Country, string CountryCode, IReadOnlyList<ZipPlace> Places);

/// <summary>Client for Zippopotam.us (https://zippopotam.us): postal code to place lookup.</summary>
public sealed partial class ZipClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://api.zippopotam.us/");

    public override string ApiName => "Zippopotam.us";

    /// <summary>Looks up a postal code. Returns null when the input is invalid or the code is unknown.</summary>
    public async Task<ZipLookup?> LookupAsync(string countryCode, string postCode, CancellationToken cancellationToken = default)
    {
        countryCode = countryCode.Trim();
        postCode = postCode.Trim();
        if (!CountryCodePattern().IsMatch(countryCode) || !PostCodePattern().IsMatch(postCode))
        {
            return null;
        }

        var uri = $"{countryCode.ToLowerInvariant()}/{Uri.EscapeDataString(postCode)}";
        var dto = await GetJsonAsync<ZipDto>(uri, cancellationToken, allowNotFound: true);
        if (dto?.Places is not { Count: > 0 } places)
        {
            return null;
        }

        return new ZipLookup(
            dto.PostCode ?? postCode,
            dto.Country ?? countryCode.ToUpperInvariant(),
            dto.CountryAbbreviation ?? countryCode.ToUpperInvariant(),
            places.Select(p => new ZipPlace(p.PlaceName ?? "Unknown", p.State ?? "", p.Latitude ?? "", p.Longitude ?? "")).ToList());
    }

    [GeneratedRegex("^[A-Za-z]{2}$")]
    private static partial Regex CountryCodePattern();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9 -]{0,9}$")]
    private static partial Regex PostCodePattern();

    private sealed record ZipDto(
        [property: JsonPropertyName("post code")] string? PostCode,
        string? Country,
        [property: JsonPropertyName("country abbreviation")] string? CountryAbbreviation,
        List<PlaceDto>? Places);

    private sealed record PlaceDto(
        [property: JsonPropertyName("place name")] string? PlaceName,
        string? State,
        string? Latitude,
        string? Longitude);
}
