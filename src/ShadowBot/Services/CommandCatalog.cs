using Discord.Interactions;

namespace ShadowBot.Services;

public sealed record OptionSummary(string Name, string Description, bool IsRequired);

public sealed record CommandSummary(string Name, string Description, IReadOnlyList<OptionSummary> Options);

/// <summary>Builds the /help listing from the commands actually registered with the InteractionService.</summary>
public static class CommandCatalog
{
    public static IReadOnlyList<CommandSummary> From(IEnumerable<SlashCommandInfo> commands) =>
        commands
            .Select(c => new CommandSummary(
                c.Name,
                c.Description,
                c.Parameters.Select(p => new OptionSummary(p.Name, p.Description, p.IsRequired)).ToList()))
            .OrderBy(c => c.Name, StringComparer.Ordinal)
            .ToList();
}
