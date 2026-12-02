using Discord;
using ShadowBot.Services;

namespace ShadowBot.Formatting;

public sealed class TriviaReplies(EmbedFactory embeds)
{
    public const string CustomIdPrefix = "trivia:";
    public const int MaxButtonLabelLength = 80;

    public static string CustomId(string roundId, int answerIndex) => $"{CustomIdPrefix}{roundId}:{answerIndex}";

    public Embed Question(TriviaRound round) =>
        Base(round)
            .AddField("Time", $"{(int)TriviaGame.AnswerWindow.TotalSeconds} seconds. The first answer counts!")
            .Build();

    public Embed Answered(TriviaAnswer answer, string userMention)
    {
        var result = answer.IsCorrect
            ? $"✅ {userMention} got it right: **{answer.ChosenAnswer}**"
            : $"❌ {userMention} picked **{answer.ChosenAnswer}**. The correct answer was **{answer.Round.CorrectAnswer}**.";
        return Base(answer.Round).AddField("Result", result).Build();
    }

    public Embed TimedOut(TriviaRound round) =>
        Base(round)
            .AddField("Result", $"⏰ Time's up! The correct answer was **{round.CorrectAnswer}**.")
            .Build();

    public Embed Expired() =>
        embeds.Create("🧠 Too late", "This question has already been answered or has expired. Start a new one with `/trivia`.").Build();

    public Embed NoQuestions() =>
        embeds.Create("🧠 No questions found", "There are no questions for that category and difficulty. Try a different combination.").Build();

    /// <summary>One clickable button per answer.</summary>
    public MessageComponent Buttons(TriviaRound round)
    {
        var builder = new ComponentBuilder();
        for (var i = 0; i < round.Answers.Count; i++)
        {
            builder.WithButton(Label(round.Answers[i]), CustomId(round.Id, i), ButtonStyle.Primary);
        }

        return builder.Build();
    }

    /// <summary>
    /// The same buttons, all disabled: the correct answer in green, a wrong pick in red,
    /// the rest grey. <paramref name="chosenIndex"/> is null when the round timed out.
    /// </summary>
    public MessageComponent ResolvedButtons(TriviaRound round, int? chosenIndex)
    {
        var builder = new ComponentBuilder();
        for (var i = 0; i < round.Answers.Count; i++)
        {
            var style = i == round.CorrectIndex ? ButtonStyle.Success
                : i == chosenIndex ? ButtonStyle.Danger
                : ButtonStyle.Secondary;
            builder.WithButton(Label(round.Answers[i]), CustomId(round.Id, i), style, disabled: true);
        }

        return builder.Build();
    }

    public static string Label(string answer) =>
        answer.Length <= MaxButtonLabelLength ? answer : string.Concat(answer.AsSpan(0, MaxButtonLabelLength - 1), "…");

    private EmbedBuilder Base(TriviaRound round)
    {
        var question = round.Question;
        return embeds.Create("🧠 Trivia", $"**{question.Question}**")
            .AddField("Category", question.Category, inline: true)
            .AddField("Difficulty", Capitalize(question.Difficulty), inline: true);
    }

    private static string Capitalize(string value) =>
        string.IsNullOrEmpty(value) ? "Unknown" : char.ToUpperInvariant(value[0]) + value[1..];
}
