using Discord;
using Microsoft.Extensions.Logging;

namespace ShadowBot.Infrastructure;

public static class DiscordLogging
{
    /// <summary>Maps Discord.Net's log severity to the matching <see cref="LogLevel"/>.</summary>
    public static LogLevel ToLogLevel(LogSeverity severity) => severity switch
    {
        LogSeverity.Critical => LogLevel.Critical,
        LogSeverity.Error => LogLevel.Error,
        LogSeverity.Warning => LogLevel.Warning,
        LogSeverity.Info => LogLevel.Information,
        LogSeverity.Verbose => LogLevel.Debug,
        _ => LogLevel.Trace,
    };
}
