using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShadowBot.Clients;
using ShadowBot.Configuration;
using ShadowBot.Formatting;
using ShadowBot.Services;

namespace ShadowBot.Infrastructure;

public static class ServiceCollectionExtensions
{
    public const string MissingTokenMessage =
        "Discord bot token is missing. Set the Discord__Token environment variable or run: dotnet user-secrets set \"Discord:Token\" \"<token>\"";

    /// <summary>Registers everything the bot needs: Discord client, interactions, API clients and services.</summary>
    public static IServiceCollection AddShadowBot(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DiscordOptions>()
            .Bind(configuration.GetSection(DiscordOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Token), MissingTokenMessage)
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Random.Shared);

        // Slash commands need no privileged intents.
        services.AddSingleton(_ => new DiscordSocketClient(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds,
            LogLevel = LogSeverity.Info,
        }));
        services.AddSingleton(sp => new InteractionService(
            sp.GetRequiredService<DiscordSocketClient>(),
            new InteractionServiceConfig
            {
                LogLevel = LogSeverity.Info,
                DefaultRunMode = RunMode.Async,
                UseCompiledLambda = true,
            }));

        services.AddHttpClient<JokeClient>(c => c.BaseAddress = JokeClient.BaseAddress);
        services.AddHttpClient<BoredClient>(c => c.BaseAddress = BoredClient.BaseAddress);
        services.AddHttpClient<ZipClient>(c => c.BaseAddress = ZipClient.BaseAddress);

        services.AddSingleton<EmbedFactory>();
        services.AddSingleton<GeneralReplies>();
        services.AddSingleton<FunReplies>();
        services.AddSingleton<LookupReplies>();
        services.AddSingleton<GreetingService>();

        services.AddSingleton<InteractionHandler>();
        services.AddHostedService<DiscordBotService>();
        return services;
    }
}
