using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

public sealed class BoredClientTests
{
    [Fact]
    public async Task Parses_activity()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.Bored);
        var client = new BoredClient(handler.CreateClient(BoredClient.BaseAddress));

        var activity = await client.GetRandomActivityAsync();

        Assert.Equal("Take a spontaneous road trip with some friends", activity.Activity);
        Assert.Equal("social", activity.Type);
        Assert.Equal(4, activity.Participants);
        Assert.Equal(0.2, activity.Price);
        Assert.Equal("https://www.boredapi.com/api/activity", handler.LastRequestUri.ToString());
    }

    [Fact]
    public async Task Missing_activity_throws()
    {
        var handler = StubHttpMessageHandler.Json("""{"error":"No activity found with the specified parameters"}""");
        var client = new BoredClient(handler.CreateClient(BoredClient.BaseAddress));

        await Assert.ThrowsAsync<ExternalApiException>(() => client.GetRandomActivityAsync());
    }

    [Fact]
    public async Task Zero_participants_is_reported_as_one()
    {
        var handler = StubHttpMessageHandler.Json("""{"activity":"Read a book","type":"education","participants":0,"price":0}""");
        var client = new BoredClient(handler.CreateClient(BoredClient.BaseAddress));

        var activity = await client.GetRandomActivityAsync();

        Assert.Equal(1, activity.Participants);
    }
}

public sealed class QuoteClientTests
{
    [Fact]
    public async Task Parses_quote()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.Quote);
        var client = new QuoteClient(handler.CreateClient(QuoteClient.BaseAddress));

        var quote = await client.GetRandomQuoteAsync();

        Assert.StartsWith("When proven wrong", quote.Text);
        Assert.Equal("Ali ibn Abi Talib (R.A)", quote.Author);
        Assert.Equal("https://dummyjson.com/quotes/random", handler.LastRequestUri.ToString());
    }

    [Fact]
    public async Task Missing_author_becomes_unknown()
    {
        var handler = StubHttpMessageHandler.Json("""{"id":1,"quote":"  Be yourself.  ","author":""}""");
        var client = new QuoteClient(handler.CreateClient(QuoteClient.BaseAddress));

        var quote = await client.GetRandomQuoteAsync();

        Assert.Equal("Be yourself.", quote.Text);
        Assert.Equal("Unknown", quote.Author);
    }

    [Fact]
    public async Task Missing_quote_throws()
    {
        var handler = StubHttpMessageHandler.Json("""{"message":"Quote not found"}""");
        var client = new QuoteClient(handler.CreateClient(QuoteClient.BaseAddress));

        await Assert.ThrowsAsync<ExternalApiException>(() => client.GetRandomQuoteAsync());
    }
}
