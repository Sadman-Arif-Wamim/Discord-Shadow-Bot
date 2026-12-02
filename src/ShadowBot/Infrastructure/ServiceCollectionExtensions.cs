using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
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
        services.AddOptions<BotOptions>()
            .Bind(configuration.GetSection(BotOptions.SectionName))
            .Validate(o => o.CooldownSeconds is >= 0 and <= 3600, "Bot:CooldownSeconds must be between 0 and 3600.")
            .Validate(o => Uri.TryCreate(o.RepositoryUrl, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http",
                "Bot:RepositoryUrl must be an absolute http(s) URL.")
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

        services.AddApiClient<JokeClient>(JokeClient.BaseAddress);
        services.AddApiClient<BoredClient>(BoredClient.BaseAddress);
        services.AddApiClient<ZipClient>(ZipClient.BaseAddress);
        services.AddApiClient<WeatherClient>(WeatherClient.BaseAddress);
        services.AddApiClient<TriviaClient>(TriviaClient.BaseAddress);
        services.AddApiClient<QuoteClient>(QuoteClient.BaseAddress);

        services.AddSingleton<EmbedFactory>();
        services.AddSingleton<GeneralReplies>();
        services.AddSingleton<FunReplies>();
        services.AddSingleton<LookupReplies>();
        services.AddSingleton<TriviaReplies>();
        services.AddSingleton<GreetingService>();
        services.AddSingleton<CooldownTracker>();
        services.AddSingleton<TriviaGame>();
        services.AddSingleton<BotInfo>();

        services.AddSingleton<InteractionHandler>();
        services.AddHostedService<DiscordBotService>();
        return services;
    }

    /// <summary>
    /// Registers a typed client for one external API with a timeout and retry policy:
    /// up to 2 retries on transient errors, 5s per attempt and 12s overall.
    /// </summary>
    public static IHttpClientBuilder AddApiClient<TClient>(this IServiceCollection services, Uri baseAddress)
        where TClient : class
    {
        var builder = services.AddHttpClient<TClient>(client =>
        {
            client.BaseAddress = baseAddress;
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"ShadowBot/{AppVersion.Current}");
        });

        builder.AddStandardResilienceHandler(options =>
        {
            options.Retry.MaxRetryAttempts = 2;
            options.Retry.Delay = TimeSpan.FromMilliseconds(500);
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(12);
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        });

        return builder;
    }
}
