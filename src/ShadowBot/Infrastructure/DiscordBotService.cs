using System.Reflection;
using Discord;
using Discord.Commands;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShadowBot.Configuration;

namespace ShadowBot.Infrastructure;

public sealed class DiscordBotService(
    DiscordSocketClient client,
    CommandService commands,
    IServiceProvider services,
    IOptions<DiscordOptions> options,
    ILogger<DiscordBotService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        client.Log += LogAsync;
        commands.Log += LogAsync;
        client.Ready += OnReadyAsync;
        client.MessageReceived += HandleCommandAsync;

        await commands.AddModulesAsync(Assembly.GetEntryAssembly(), services);
        await client.LoginAsync(TokenType.Bot, options.Value.Token);
        await client.StartAsync();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await client.StopAsync();
        await client.LogoutAsync();
    }

    private Task OnReadyAsync()
    {
        logger.LogInformation("Bot ready as {User} in {GuildCount} guild(s)", client.CurrentUser, client.Guilds.Count);
        return Task.CompletedTask;
    }

    // Legacy s! prefix handler, kept until Phase 2 replaces it with slash commands.
    private async Task HandleCommandAsync(SocketMessage arg)
    {
        if (arg is not SocketUserMessage message || message.Author.IsBot) return;

        int argPos = 0;
        if (!message.HasStringPrefix("s!", ref argPos)) return;

        var context = new SocketCommandContext(client, message);
        var result = await commands.ExecuteAsync(context, argPos, services);
        if (!result.IsSuccess)
            logger.LogWarning("Command failed: {Error}", result.ErrorReason);
    }

    private Task LogAsync(LogMessage message)
    {
        var level = message.Severity switch
        {
            LogSeverity.Critical => LogLevel.Critical,
            LogSeverity.Error => LogLevel.Error,
            LogSeverity.Warning => LogLevel.Warning,
            LogSeverity.Info => LogLevel.Information,
            LogSeverity.Verbose => LogLevel.Debug,
            _ => LogLevel.Trace,
        };
        logger.Log(level, message.Exception, "[{Source}] {Message}", message.Source, message.Message);
        return Task.CompletedTask;
    }
}
