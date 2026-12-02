using Discord.Interactions;
using Discord.WebSocket;
using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Infrastructure;
using ShadowBot.Services;

namespace ShadowBot.Modules;

public sealed class TriviaModule(
    TriviaClient trivia,
    TriviaGame game,
    TriviaReplies replies) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("trivia", "Answer a trivia question with buttons")]
    [UserCooldown]
    public async Task TriviaAsync(
        [Summary("category", "Question category")] TriviaCategory category = TriviaCategory.Any,
        [Summary("difficulty", "How hard the question is")] TriviaDifficulty difficulty = TriviaDifficulty.Any)
    {
        await DeferAsync();
        var question = await trivia.GetQuestionAsync(category, difficulty);
        if (question is null)
        {
            await FollowupAsync(embed: replies.NoQuestions());
            return;
        }

        var interaction = Context.Interaction;
        var round = game.Start(question, async expired =>
            await interaction.ModifyOriginalResponseAsync(message =>
            {
                message.Embed = replies.TimedOut(expired);
                message.Components = replies.ResolvedButtons(expired, chosenIndex: null);
            }));

        await FollowupAsync(embed: replies.Question(round), components: replies.Buttons(round));
    }

    [ComponentInteraction(TriviaReplies.CustomIdPrefix + "*:*", ignoreGroupNames: true)]
    public async Task AnswerAsync(string roundId, int answerIndex)
    {
        if (!game.TryAnswer(roundId, answerIndex, out var answer) || answer is null)
        {
            await RespondAsync(embed: replies.Expired(), ephemeral: true);
            return;
        }

        var component = (SocketMessageComponent)Context.Interaction;
        await component.UpdateAsync(message =>
        {
            message.Embed = replies.Answered(answer, Context.User.Mention);
            message.Components = replies.ResolvedButtons(answer.Round, answer.ChosenIndex);
        });
    }
}
