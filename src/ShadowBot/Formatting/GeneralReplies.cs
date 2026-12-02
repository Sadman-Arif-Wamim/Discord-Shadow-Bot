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
}
