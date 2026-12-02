using System.Runtime.InteropServices;
using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Options;
using ShadowBot.Configuration;
using ShadowBot.Formatting;
using ShadowBot.Services;

namespace ShadowBot.Modules;

public sealed class GeneralModule(
    InteractionService interactions,
    GreetingService greetings,
    GeneralReplies replies,
    BotInfo botInfo,
    IOptions<BotOptions> options) : InteractionModuleBase<SocketInteractionContext>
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

    [SlashCommand("ping", "Check the bot's connection latency")]
    public Task PingAsync() =>
        RespondAsync(embed: replies.Ping(Context.Client.Latency));

    [SlashCommand("about", "Version, uptime and source code link")]
    public Task AboutAsync() =>
        RespondAsync(embed: replies.About(new AboutInfo(
            botInfo.Version,
            botInfo.Uptime,
            Context.Client.Guilds.Count,
            RuntimeInformation.FrameworkDescription,
            DiscordConfig.Version,
            options.Value.RepositoryUrl)));
}
