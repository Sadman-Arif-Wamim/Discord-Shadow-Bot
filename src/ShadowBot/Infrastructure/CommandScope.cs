namespace ShadowBot.Infrastructure;

/// <summary>Where slash commands are registered: one guild (instant) or globally.</summary>
public sealed record CommandScope(ulong? GuildId)
{
    public static CommandScope Global { get; } = new((ulong?)null);

    public bool IsGlobal => GuildId is null;

    /// <summary>
    /// Development with a configured guild registers to that guild so changes show up
    /// instantly. Everything else registers globally.
    /// </summary>
    public static CommandScope Choose(bool isDevelopment, ulong? devGuildId) =>
        isDevelopment && devGuildId is > 0 ? new CommandScope(devGuildId) : Global;
}
