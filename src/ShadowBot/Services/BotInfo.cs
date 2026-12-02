using ShadowBot.Infrastructure;

namespace ShadowBot.Services;

/// <summary>Version and uptime for /about. Created at startup so uptime starts with the bot.</summary>
public sealed class BotInfo(TimeProvider timeProvider)
{
    public DateTimeOffset StartedAt { get; } = timeProvider.GetUtcNow();

    public TimeSpan Uptime => timeProvider.GetUtcNow() - StartedAt;

    public string Version => AppVersion.Current;

    /// <summary>Formats a duration like "2d 3h 4m", or "42s" when under a minute.</summary>
    public static string FormatUptime(TimeSpan uptime)
    {
        if (uptime < TimeSpan.FromMinutes(1))
        {
            return $"{Math.Max(0, (int)uptime.TotalSeconds)}s";
        }

        var parts = new List<string>(3);
        if (uptime.Days > 0) parts.Add($"{uptime.Days}d");
        if (uptime.Hours > 0 || uptime.Days > 0) parts.Add($"{uptime.Hours}h");
        parts.Add($"{uptime.Minutes}m");
        return string.Join(' ', parts);
    }
}
