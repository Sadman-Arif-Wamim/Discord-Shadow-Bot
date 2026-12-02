namespace ShadowBot.Configuration;

/// <summary>Discord connection settings, bound from the <c>Discord</c> config section.</summary>
public sealed class DiscordOptions
{
    public const string SectionName = "Discord";

    /// <summary>
    /// Bot token. Supplied only through the <c>Discord__Token</c> environment variable
    /// or user-secrets, never from a committed file.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Optional guild (server) ID. In the Development environment, slash commands are
    /// registered to this guild so changes show up instantly.
    /// </summary>
    public ulong? DevGuildId { get; set; }
}
