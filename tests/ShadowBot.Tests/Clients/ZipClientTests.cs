using System.Net;
using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

public sealed class ZipClientTests
{
    [Fact]
    public async Task Parses_lookup()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.Zip);
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        var lookup = await client.LookupAsync("US", "90210");

        Assert.NotNull(lookup);
        Assert.Equal("90210", lookup.PostCode);
        Assert.Equal("United States", lookup.Country);
        Assert.Equal("US", lookup.CountryCode);
        var place = Assert.Single(lookup.Places);
        Assert.Equal(new ZipPlace("Beverly Hills", "California", "34.0901", "-118.4065"), place);
    }

    [Fact]
    public async Task Parses_multiple_places()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.ZipMultiple);
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        var lookup = await client.LookupAsync("de", "10115");

        Assert.Equal(2, lookup!.Places.Count);
    }

    [Fact]
    public async Task Lowercases_country_and_escapes_code()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.Zip);
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        await client.LookupAsync(" GB ", "SW1A 1AA");

        Assert.Equal("https://api.zippopotam.us/gb/SW1A%201AA", handler.LastRequestUri.AbsoluteUri);
    }

    [Fact]
    public async Task Not_found_returns_null()
    {
        var handler = StubHttpMessageHandler.Status(HttpStatusCode.NotFound, "{}");
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        Assert.Null(await client.LookupAsync("us", "00000"));
    }

    [Fact]
    public async Task Empty_object_returns_null()
    {
        var handler = StubHttpMessageHandler.Json("{}");
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        Assert.Null(await client.LookupAsync("us", "00000"));
    }

    [Theory]
    [InlineData("usa", "90210")]
    [InlineData("u1", "90210")]
    [InlineData("us", "")]
    [InlineData("us", "../../admin")]
    [InlineData("us", "12345678901")]
    public async Task Invalid_input_returns_null_without_calling_api(string country, string code)
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.Zip);
        var client = new ZipClient(handler.CreateClient(ZipClient.BaseAddress));

        Assert.Null(await client.LookupAsync(country, code));
        Assert.Empty(handler.RequestUris);
    }
}
