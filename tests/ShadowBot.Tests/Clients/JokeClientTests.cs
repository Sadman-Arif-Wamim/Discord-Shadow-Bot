using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

public sealed class JokeClientTests
{
    [Fact]
    public async Task Parses_single_joke()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.JokeSingle);
        var client = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));

        var joke = await client.GetRandomJokeAsync();

        Assert.Equal("Programming", joke.Category);
        Assert.StartsWith("I've got a really good UDP joke", joke.Text);
        Assert.Null(joke.Punchline);
    }

    [Fact]
    public async Task Parses_two_part_joke()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.JokeTwoPart);
        var client = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));

        var joke = await client.GetRandomJokeAsync();

        Assert.Equal("Why should you never talk to pi?", joke.Text);
        Assert.Equal("Because it will go on forever.", joke.Punchline);
    }

    [Fact]
    public async Task Requests_safe_mode()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.JokeSingle);
        var client = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));

        await client.GetRandomJokeAsync();

        Assert.Equal("https://v2.jokeapi.dev/joke/Any?safe-mode", handler.LastRequestUri.ToString());
    }

    [Fact]
    public async Task Api_error_flag_throws()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.JokeError);
        var client = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));

        await Assert.ThrowsAsync<ExternalApiException>(() => client.GetRandomJokeAsync());
    }

    [Fact]
    public async Task Empty_object_throws()
    {
        var handler = StubHttpMessageHandler.Json("{}");
        var client = new JokeClient(handler.CreateClient(JokeClient.BaseAddress));

        await Assert.ThrowsAsync<ExternalApiException>(() => client.GetRandomJokeAsync());
    }
}
