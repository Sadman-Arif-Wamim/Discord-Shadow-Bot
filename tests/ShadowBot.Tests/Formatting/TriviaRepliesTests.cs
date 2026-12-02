using Discord;
using ShadowBot.Formatting;
using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Formatting;

public sealed class TriviaRepliesTests
{
    private readonly TriviaReplies _replies = new(TestData.Embeds());

    private static readonly TriviaRound Round = new(
        "abc123def456", TestData.MultipleChoice(), ["Ruby", "Python", "Go", "Java"], CorrectIndex: 1);

    private static List<ButtonComponent> ButtonsOf(MessageComponent component) =>
        component.Components.OfType<ActionRowComponent>().SelectMany(row => row.Components).OfType<ButtonComponent>().ToList();

    [Fact]
    public void Question_shows_question_category_difficulty_and_time()
    {
        var embed = _replies.Question(Round);

        Assert.Equal("🧠 Trivia", embed.Title);
        Assert.Equal("**Which language is Django written in?**", embed.Description);
        Assert.Equal("Science: Computers", embed.Fields.Single(f => f.Name == "Category").Value);
        Assert.Equal("Easy", embed.Fields.Single(f => f.Name == "Difficulty").Value);
        Assert.Contains("30 seconds", embed.Fields.Single(f => f.Name == "Time").Value);
    }

    [Fact]
    public void Buttons_have_one_enabled_primary_button_per_answer()
    {
        var buttons = ButtonsOf(_replies.Buttons(Round));

        Assert.Equal(Round.Answers, buttons.Select(b => b.Label));
        Assert.Equal(["trivia:abc123def456:0", "trivia:abc123def456:1", "trivia:abc123def456:2", "trivia:abc123def456:3"], buttons.Select(b => b.CustomId));
        Assert.All(buttons, b => Assert.False(b.IsDisabled));
        Assert.All(buttons, b => Assert.Equal(ButtonStyle.Primary, b.Style));
    }

    [Fact]
    public void Resolved_buttons_after_wrong_answer_are_disabled_and_coloured()
    {
        var buttons = ButtonsOf(_replies.ResolvedButtons(Round, chosenIndex: 3));

        Assert.All(buttons, b => Assert.True(b.IsDisabled));
        Assert.Equal([ButtonStyle.Secondary, ButtonStyle.Success, ButtonStyle.Secondary, ButtonStyle.Danger], buttons.Select(b => b.Style));
    }

    [Fact]
    public void Resolved_buttons_after_timeout_only_highlight_correct_answer()
    {
        var buttons = ButtonsOf(_replies.ResolvedButtons(Round, chosenIndex: null));

        Assert.All(buttons, b => Assert.True(b.IsDisabled));
        Assert.Equal([ButtonStyle.Secondary, ButtonStyle.Success, ButtonStyle.Secondary, ButtonStyle.Secondary], buttons.Select(b => b.Style));
    }

    [Fact]
    public void Correct_answer_result()
    {
        var embed = _replies.Answered(new TriviaAnswer(Round, 1), "<@42>");

        Assert.Equal("✅ <@42> got it right: **Python**", embed.Fields.Single(f => f.Name == "Result").Value);
    }

    [Fact]
    public void Wrong_answer_result_reveals_correct_answer()
    {
        var embed = _replies.Answered(new TriviaAnswer(Round, 0), "<@42>");

        Assert.Equal("❌ <@42> picked **Ruby**. The correct answer was **Python**.", embed.Fields.Single(f => f.Name == "Result").Value);
    }

    [Fact]
    public void Timed_out_result_reveals_correct_answer()
    {
        var embed = _replies.TimedOut(Round);

        Assert.Equal("⏰ Time's up! The correct answer was **Python**.", embed.Fields.Single(f => f.Name == "Result").Value);
    }

    [Fact]
    public void Long_answers_are_truncated_to_the_button_label_limit()
    {
        var label = TriviaReplies.Label(new string('x', 120));

        Assert.Equal(TriviaReplies.MaxButtonLabelLength, label.Length);
        Assert.EndsWith("…", label);
        Assert.Equal("short", TriviaReplies.Label("short"));
    }

    [Fact]
    public void Custom_ids_fit_discords_limit()
    {
        Assert.True(TriviaReplies.CustomId(Guid.NewGuid().ToString("N"), 3).Length <= 100);
    }
}
