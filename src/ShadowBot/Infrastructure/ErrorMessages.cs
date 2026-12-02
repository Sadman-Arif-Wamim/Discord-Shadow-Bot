using Discord.Interactions;
using ShadowBot.Clients;

namespace ShadowBot.Infrastructure;

/// <summary>Short, friendly error text for users. Exception details only ever go to the log.</summary>
public static class ErrorMessages
{
    public const string Generic = "Something went wrong on my end. Please try again in a moment.";
    public const string UnknownCommand = "That command isn't available anymore. Discord may still be updating the command list.";
    public const string BadInput = "I couldn't understand one of the options. Check `/help` for how to use this command.";

    public static string ForException(Exception exception) => exception switch
    {
        ExternalApiException { IsRateLimited: true } api =>
            $"{Capitalize(api.ApiName)} is getting too many requests right now. Try again in a few seconds.",
        ExternalApiException api =>
            $"I couldn't reach {api.ApiName} right now. Please try again in a bit.",
        _ => Generic,
    };

    public static string ForError(InteractionCommandError? error, string? reason) => error switch
    {
        // Precondition reasons (like cooldowns) are written for users already.
        InteractionCommandError.UnmetPrecondition when !string.IsNullOrWhiteSpace(reason) => reason,
        InteractionCommandError.UnknownCommand => UnknownCommand,
        InteractionCommandError.ConvertFailed or InteractionCommandError.BadArgs or InteractionCommandError.ParseFailed => BadInput,
        _ => Generic,
    };

    public static string Cooldown(string command, TimeSpan retryAfter)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        return $"Slow down! You can use `/{command}` again in {seconds}s.";
    }

    private static string Capitalize(string value) =>
        value.Length == 0 ? value : char.ToUpperInvariant(value[0]) + value[1..];
}
