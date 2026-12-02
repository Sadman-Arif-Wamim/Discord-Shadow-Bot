using Microsoft.Extensions.Time.Testing;
using ShadowBot.Clients;
using ShadowBot.Formatting;

namespace ShadowBot.Tests.Helpers;

public static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 2, 18, 30, 0, TimeSpan.Zero);

    public static FakeTimeProvider Time() => new(Now);

    public static EmbedFactory Embeds(TimeProvider? time = null) => new(time ?? Time());

    public static TriviaQuestion MultipleChoice(string correct = "Python") =>
        new("Science: Computers", "easy", "Which language is Django written in?", correct, ["Ruby", "Go", "Java"], IsTrueFalse: false);

    public static TriviaQuestion TrueFalse(string correct = "True") =>
        new("General Knowledge", "hard", "The letter Å means river in Scandinavian languages.", correct, [correct == "True" ? "False" : "True"], IsTrueFalse: true);
}
