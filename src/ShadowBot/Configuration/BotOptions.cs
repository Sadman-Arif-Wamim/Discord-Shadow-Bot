namespace ShadowBot.Configuration;

/// <summary>General bot behaviour, bound from the <c>Bot</c> config section.</summary>
public sealed class BotOptions
{
    public const string SectionName = "Bot";

    /// <summary>Per-user cooldown, in seconds, on commands that call external APIs. 0 disables it. Range 0–3600.</summary>
    public int CooldownSeconds { get; set; } = 5;

    /// <summary>Repository link shown by /about.</summary>
    public string RepositoryUrl { get; set; } = "https://github.com/Sadman-Arif-Wamim/Discord-Shadow-Bot";
}
