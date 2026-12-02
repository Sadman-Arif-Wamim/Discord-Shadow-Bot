using ShadowBot.Clients;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Clients;

public sealed class TriviaClientTests
{
    [Fact]
    public async Task Parses_and_decodes_multiple_choice_question()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.TriviaMultiple);
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        var question = await client.GetQuestionAsync();

        Assert.NotNull(question);
        Assert.Equal("Science: Computers", question.Category);
        Assert.Equal("easy", question.Difficulty);
        Assert.Equal("Which computer language would you associate Django framework with?", question.Question);
        Assert.Equal("Python", question.CorrectAnswer);
        Assert.Equal(["C#", "C++", "Java"], question.IncorrectAnswers);
        Assert.False(question.IsTrueFalse);
    }

    [Fact]
    public async Task Parses_true_false_question_with_unicode()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.TriviaBoolean);
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        var question = await client.GetQuestionAsync();

        Assert.True(question!.IsTrueFalse);
        Assert.Contains("letter Å means river", question.Question);
    }

    [Fact]
    public async Task No_results_returns_null()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.TriviaNoResults);
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        Assert.Null(await client.GetQuestionAsync(TriviaCategory.Vehicles, TriviaDifficulty.Hard));
    }

    [Fact]
    public async Task Response_code_5_is_rate_limited()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.TriviaRateLimited);
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        var ex = await Assert.ThrowsAsync<ExternalApiException>(() => client.GetQuestionAsync());
        Assert.True(ex.IsRateLimited);
    }

    [Fact]
    public async Task Other_response_codes_throw()
    {
        var handler = StubHttpMessageHandler.Json(CannedJson.TriviaInvalidParameter);
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        var ex = await Assert.ThrowsAsync<ExternalApiException>(() => client.GetQuestionAsync());
        Assert.False(ex.IsRateLimited);
    }

    [Fact]
    public async Task Success_code_without_results_returns_null()
    {
        var handler = StubHttpMessageHandler.Json("""{"response_code":0,"results":[]}""");
        var client = new TriviaClient(handler.CreateClient(TriviaClient.BaseAddress));

        Assert.Null(await client.GetQuestionAsync());
    }

    [Theory]
    [InlineData(TriviaCategory.Any, TriviaDifficulty.Any, "api.php?amount=1&encode=url3986")]
    [InlineData(TriviaCategory.Computers, TriviaDifficulty.Any, "api.php?amount=1&encode=url3986&category=18")]
    [InlineData(TriviaCategory.Any, TriviaDifficulty.Hard, "api.php?amount=1&encode=url3986&difficulty=hard")]
    [InlineData(TriviaCategory.CartoonsAndAnimation, TriviaDifficulty.Easy, "api.php?amount=1&encode=url3986&category=32&difficulty=easy")]
    public void Builds_query_from_options(TriviaCategory category, TriviaDifficulty difficulty, string expected)
    {
        Assert.Equal(expected, TriviaClient.BuildUri(category, difficulty));
    }

    [Fact]
    public void Every_category_maps_to_a_valid_open_trivia_db_id()
    {
        var ids = Enum.GetValues<TriviaCategory>().Where(c => c != TriviaCategory.Any).Select(c => (int)c).ToList();

        Assert.Equal(Enumerable.Range(9, 24), ids);
    }
}
