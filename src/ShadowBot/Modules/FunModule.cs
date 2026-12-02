using Discord.Interactions;
using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Infrastructure;

namespace ShadowBot.Modules;

public sealed class FunModule(
    JokeClient jokes,
    BoredClient bored,
    QuoteClient quotes,
    FunReplies replies) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("joke", "Tell a random (safe-for-work) joke")]
    [UserCooldown]
    public async Task JokeAsync()
    {
        await DeferAsync();
        var joke = await jokes.GetRandomJokeAsync();
        await FollowupAsync(embed: replies.Joke(joke));
    }

    [SlashCommand("bored", "Suggest something to do")]
    [UserCooldown]
    public async Task BoredAsync()
    {
        await DeferAsync();
        var activity = await bored.GetRandomActivityAsync();
        await FollowupAsync(embed: replies.Activity(activity));
    }

    [SlashCommand("inspire", "Share an inspirational quote")]
    [UserCooldown]
    public async Task InspireAsync()
    {
        await DeferAsync();
        var quote = await quotes.GetRandomQuoteAsync();
        await FollowupAsync(embed: replies.Quote(quote));
    }
}
