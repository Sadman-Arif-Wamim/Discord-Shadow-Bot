using System.Globalization;
using System.Text;
using Discord;
using ShadowBot.Services;

namespace ShadowBot.Formatting;

public sealed class GeneralReplies(EmbedFactory embeds)
{
    public Embed Help(IReadOnlyList<CommandSummary> commands)
    {
        var text = new StringBuilder();
        foreach (var command in commands)
        {
            text.Append("**/").Append(command.Name).Append("**");
            foreach (var option in command.Options)
            {
                text.Append(option.IsRequired ? $" `{option.Name}`" : $" `[{option.Name}]`");
            }

            text.Append(" — ").AppendLine(command.Description);
        }

        text.AppendLine().Append("Options in `[brackets]` are optional.");
        return embeds.Create("📖 Commands", text.ToString()).Build();
    }

    public Embed Greeting(string message) => embeds.Create(description: message).Build();

    /// <summary><paramref name="latencyMs"/> is the gateway heartbeat round trip; 0 means not measured yet.</summary>
    public Embed Ping(int latencyMs) =>
        embeds.Create("🏓 Pong!", latencyMs > 0
            ? $"Gateway latency: **{latencyMs.ToString(CultureInfo.InvariantCulture)} ms**"
            : "Gateway latency hasn't been measured yet. Try again in a few seconds.").Build();

    public Embed About(AboutInfo info) =>
        embeds.Create("🤖 About Shadow Bot", "A small, modern Discord bot built with .NET and Discord.Net.")
            .AddField("Version", info.Version, inline: true)
            .AddField("Uptime", BotInfo.FormatUptime(info.Uptime), inline: true)
            .AddField("Servers", info.GuildCount.ToString(CultureInfo.InvariantCulture), inline: true)
            .AddField("Runtime", info.Runtime, inline: true)
            .AddField("Library", $"Discord.Net {info.LibraryVersion}", inline: true)
            .AddField("Source", $"[GitHub]({info.RepositoryUrl})", inline: true)
            .WithUrl(info.RepositoryUrl)
            .Build();
}

public sealed record AboutInfo(string Version, TimeSpan Uptime, int GuildCount, string Runtime, string LibraryVersion, string RepositoryUrl);
