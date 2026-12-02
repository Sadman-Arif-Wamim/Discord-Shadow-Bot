using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShadowBot.Configuration;
using ShadowBot.Services;

namespace ShadowBot.Infrastructure;

/// <summary>
/// Limits how often one user can run a command. The length comes from
/// <see cref="BotOptions.CooldownSeconds"/>. Used on commands that call external APIs.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class UserCooldownAttribute : PreconditionAttribute
{
    public override Task<PreconditionResult> CheckRequirementsAsync(
        IInteractionContext context, ICommandInfo commandInfo, IServiceProvider services)
    {
        var tracker = services.GetRequiredService<CooldownTracker>();
        var cooldown = TimeSpan.FromSeconds(services.GetRequiredService<IOptions<BotOptions>>().Value.CooldownSeconds);

        var result = tracker.TryAcquire(context.User.Id, commandInfo.Name, cooldown, out var retryAfter)
            ? PreconditionResult.FromSuccess()
            : PreconditionResult.FromError(ErrorMessages.Cooldown(commandInfo.Name, retryAfter));
        return Task.FromResult(result);
    }
}
