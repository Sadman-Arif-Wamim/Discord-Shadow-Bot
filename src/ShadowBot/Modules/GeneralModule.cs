using Discord.Interactions;
using ShadowBot.Formatting;
using ShadowBot.Services;

namespace ShadowBot.Modules;

public sealed class GeneralModule(
    InteractionService interactions,
    GreetingService greetings,
    GeneralReplies replies) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("help", "List every command and what it does")]
    public Task HelpAsync() =>
        RespondAsync(embed: replies.Help(CommandCatalog.From(interactions.SlashCommands)), ephemeral: true);

    [SlashCommand("hello", "Say hello to the bot")]
    public Task HelloAsync() =>
        RespondAsync(embed: replies.Greeting(greetings.Hello(Context.User.Mention)));

    [SlashCommand("bye", "Say goodbye to the bot")]
    public Task ByeAsync() =>
        RespondAsync(embed: replies.Greeting(greetings.Goodbye(Context.User.Mention)));
}
