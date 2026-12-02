using System.Text.Json.Serialization;
using Discord.Interactions;

namespace ShadowBot.Clients;

/// <summary>Open Trivia DB categories. Values are the API's category IDs; 0 means any.</summary>
public enum TriviaCategory
{
    [ChoiceDisplay("Any category")] Any = 0,
    [ChoiceDisplay("General Knowledge")] GeneralKnowledge = 9,
    [ChoiceDisplay("Books")] Books = 10,
    [ChoiceDisplay("Film")] Film = 11,
    [ChoiceDisplay("Music")] Music = 12,
    [ChoiceDisplay("Musicals & Theatre")] MusicalsAndTheatre = 13,
    [ChoiceDisplay("Television")] Television = 14,
    [ChoiceDisplay("Video Games")] VideoGames = 15,
    [ChoiceDisplay("Board Games")] BoardGames = 16,
    [ChoiceDisplay("Science & Nature")] ScienceAndNature = 17,
    [ChoiceDisplay("Computers")] Computers = 18,
    [ChoiceDisplay("Mathematics")] Mathematics = 19,
    [ChoiceDisplay("Mythology")] Mythology = 20,
    [ChoiceDisplay("Sports")] Sports = 21,
    [ChoiceDisplay("Geography")] Geography = 22,
    [ChoiceDisplay("History")] History = 23,
    [ChoiceDisplay("Politics")] Politics = 24,
    [ChoiceDisplay("Art")] Art = 25,
    [ChoiceDisplay("Celebrities")] Celebrities = 26,
    [ChoiceDisplay("Animals")] Animals = 27,
    [ChoiceDisplay("Vehicles")] Vehicles = 28,
    [ChoiceDisplay("Comics")] Comics = 29,
    [ChoiceDisplay("Gadgets")] Gadgets = 30,
    [ChoiceDisplay("Anime & Manga")] AnimeAndManga = 31,
    [ChoiceDisplay("Cartoons & Animation")] CartoonsAndAnimation = 32,
}

public enum TriviaDifficulty
{
    [ChoiceDisplay("Any difficulty")] Any,
    [ChoiceDisplay("Easy")] Easy,
    [ChoiceDisplay("Medium")] Medium,
    [ChoiceDisplay("Hard")] Hard,
}

public sealed record TriviaQuestion(
    string Category,
    string Difficulty,
    string Question,
    string CorrectAnswer,
    IReadOnlyList<string> IncorrectAnswers,
    bool IsTrueFalse);

/// <summary>Client for Open Trivia DB (https://opentdb.com).</summary>
public sealed class TriviaClient(HttpClient http) : JsonApiClient(http)
{
    public static Uri BaseAddress { get; } = new("https://opentdb.com/");

    public override string ApiName => "Open Trivia DB";

    /// <summary>Gets one question. Returns null when no question matches the category and difficulty.</summary>
    public async Task<TriviaQuestion?> GetQuestionAsync(
        TriviaCategory category = TriviaCategory.Any,
        TriviaDifficulty difficulty = TriviaDifficulty.Any,
        CancellationToken cancellationToken = default)
    {
        var dto = await GetJsonAsync<TriviaResponseDto>(BuildUri(category, difficulty), cancellationToken);

        switch (dto?.ResponseCode)
        {
            case 0:
                break;
            case 1:
                return null;
            case 5:
                throw new ExternalApiException(ApiName, "rate limited (response code 5)", isRateLimited: true);
            default:
                throw InvalidResponse($"response code {dto?.ResponseCode}");
        }

        var result = dto.Results?.FirstOrDefault();
        if (result?.Question is null || result.CorrectAnswer is null || result.IncorrectAnswers is not { Count: > 0 })
        {
            return null;
        }

        return new TriviaQuestion(
            Decode(result.Category),
            Decode(result.Difficulty),
            Decode(result.Question),
            Decode(result.CorrectAnswer),
            result.IncorrectAnswers.Select(Decode).ToList(),
            result.Type == "boolean");
    }

    public static string BuildUri(TriviaCategory category, TriviaDifficulty difficulty)
    {
        // url3986 encoding avoids the HTML entities the default encoding returns.
        var uri = "api.php?amount=1&encode=url3986";
        if (category != TriviaCategory.Any)
        {
            uri += $"&category={(int)category}";
        }

        if (difficulty != TriviaDifficulty.Any)
        {
            uri += $"&difficulty={difficulty.ToString().ToLowerInvariant()}";
        }

        return uri;
    }

    private static string Decode(string? value) => value is null ? "" : Uri.UnescapeDataString(value);

    private sealed record TriviaResponseDto(
        [property: JsonPropertyName("response_code")] int ResponseCode,
        List<TriviaResultDto>? Results);

    private sealed record TriviaResultDto(
        string? Type,
        string? Difficulty,
        string? Category,
        string? Question,
        [property: JsonPropertyName("correct_answer")] string? CorrectAnswer,
        [property: JsonPropertyName("incorrect_answers")] List<string>? IncorrectAnswers);
}
