using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;

namespace ShadowBot.Infrastructure;

/// <summary>Routes incoming interactions (slash commands, buttons) to the interaction modules.</summary>
public sealed class InteractionHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    IServiceProvider services,
    ILogger<InteractionHandler> logger)
{
    public async Task HandleInteractionAsync(SocketInteraction interaction)
    {
        try
        {
            var context = new SocketInteractionContext(client, interaction);
            await interactions.ExecuteCommandAsync(context, services);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to dispatch interaction {InteractionId}", interaction.Id);
        }
    }
}
