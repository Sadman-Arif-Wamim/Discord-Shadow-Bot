using System.Reflection;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ShadowBot.Formatting;

namespace ShadowBot.Infrastructure;

/// <summary>
/// Routes incoming interactions (slash commands, buttons) to the modules, and is the one
/// place that turns failures into a log entry plus a short, friendly ephemeral reply.
/// </summary>
public sealed class InteractionHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    IServiceProvider services,
    EmbedFactory embeds,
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
            await ReplyWithErrorAsync(interaction, ErrorMessages.Generic);
        }
    }

    /// <summary>Called by the InteractionService after every command or component handler.</summary>
    public async Task OnInteractionExecutedAsync(ICommandInfo? command, IInteractionContext context, IResult result)
    {
        if (result.IsSuccess)
        {
            return;
        }

        string message;
        if (result is ExecuteResult { Exception: { } exception })
        {
            var root = exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
            logger.LogError(root, "/{Command} failed for user {UserId}", command?.Name, context.User.Id);
            message = ErrorMessages.ForException(root);
        }
        else
        {
            var level = result.Error == InteractionCommandError.UnmetPrecondition ? LogLevel.Debug : LogLevel.Warning;
            logger.Log(level, "/{Command} was not run for user {UserId}: {Error} {Reason}",
                command?.Name, context.User.Id, result.Error, result.ErrorReason);
            message = ErrorMessages.ForError(result.Error, result.ErrorReason);
        }

        await ReplyWithErrorAsync(context.Interaction, message);
    }

    private async Task ReplyWithErrorAsync(IDiscordInteraction interaction, string message)
    {
        var embed = embeds.Error(message);
        try
        {
            if (!interaction.HasResponded)
            {
                await interaction.RespondAsync(embed: embed, ephemeral: true);
                return;
            }

            // A slash command that deferred publicly shows "thinking…". Remove that so the
            // error can go out as an ephemeral follow-up only the user sees. Component
            // interactions keep their message (it holds the buttons).
            if (interaction is ISlashCommandInteraction)
            {
                await interaction.DeleteOriginalResponseAsync();
            }

            await interaction.FollowupAsync(embed: embed, ephemeral: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not send the error reply for interaction {InteractionId}", interaction.Id);
        }
    }
}
