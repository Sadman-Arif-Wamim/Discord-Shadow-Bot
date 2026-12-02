using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShadowBot.Configuration;
using ShadowBot.Services;

namespace ShadowBot.Infrastructure;

/// <summary>Owns the Discord connection: login, command registration and log forwarding.</summary>
public sealed class DiscordBotService(
    DiscordSocketClient client,
    InteractionService interactions,
    InteractionHandler handler,
    IServiceProvider services,
    IHostEnvironment environment,
    IOptions<DiscordOptions> options,
    BotInfo botInfo,
    ILoggerFactory loggerFactory) : IHostedService
{
    private readonly ILogger _logger = loggerFactory.CreateLogger<DiscordBotService>();
    private readonly ILogger _discordLogger = loggerFactory.CreateLogger("Discord");
    private int _commandsRegistered;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting Shadow Bot {Version} ({Environment})", botInfo.Version, environment.EnvironmentName);
        client.Log += LogAsync;
        interactions.Log += LogAsync;
        client.Ready += OnReadyAsync;
        client.InteractionCreated += handler.HandleInteractionAsync;
        interactions.InteractionExecuted += handler.OnInteractionExecutedAsync;

        await interactions.AddModulesAsync(typeof(DiscordBotService).Assembly, services);
        await client.LoginAsync(TokenType.Bot, options.Value.Token);
        await client.StartAsync();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        client.InteractionCreated -= handler.HandleInteractionAsync;
        await client.StopAsync();
        await client.LogoutAsync();
    }

    private async Task OnReadyAsync()
    {
        // Ready fires again after every reconnect; register commands only once.
        if (Interlocked.Exchange(ref _commandsRegistered, 1) == 0)
        {
            await RegisterCommandsAsync();
        }

        _logger.LogInformation("Bot ready as {User} in {GuildCount} guild(s)", client.CurrentUser, client.Guilds.Count);
    }

    private async Task RegisterCommandsAsync()
    {
        var scope = CommandScope.Choose(environment.IsDevelopment(), options.Value.DevGuildId);
        try
        {
            if (scope.GuildId is ulong guildId)
            {
                await interactions.RegisterCommandsToGuildAsync(guildId, deleteMissing: true);
                _logger.LogInformation("Registered {Count} slash commands to guild {GuildId}", interactions.SlashCommands.Count, guildId);
            }
            else
            {
                await interactions.RegisterCommandsGloballyAsync(deleteMissing: true);
                _logger.LogInformation("Registered {Count} slash commands globally (may take up to an hour to appear)", interactions.SlashCommands.Count);
                if (environment.IsDevelopment())
                {
                    _logger.LogInformation("Tip: set Discord:DevGuildId to register commands to one server instantly while developing");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register slash commands");
        }
    }

    private Task LogAsync(LogMessage message)
    {
        _discordLogger.Log(DiscordLogging.ToLogLevel(message.Severity), message.Exception,
            "[{Source}] {Message}", message.Source, message.Message);
        return Task.CompletedTask;
    }
}
