using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ShadowBot.Clients;
using ShadowBot.Infrastructure;

namespace ShadowBot.Tests.Infrastructure;

public sealed class CommandScopeTests
{
    [Fact]
    public void Development_with_guild_registers_to_that_guild()
    {
        var scope = CommandScope.Choose(isDevelopment: true, devGuildId: 123);

        Assert.Equal(123UL, scope.GuildId);
        Assert.False(scope.IsGlobal);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(true, 0UL)]
    [InlineData(false, 123UL)]
    [InlineData(false, null)]
    public void Everything_else_registers_globally(bool isDevelopment, ulong? guildId)
    {
        Assert.True(CommandScope.Choose(isDevelopment, guildId).IsGlobal);
    }
}

public sealed class DiscordLoggingTests
{
    [Theory]
    [InlineData(LogSeverity.Critical, LogLevel.Critical)]
    [InlineData(LogSeverity.Error, LogLevel.Error)]
    [InlineData(LogSeverity.Warning, LogLevel.Warning)]
    [InlineData(LogSeverity.Info, LogLevel.Information)]
    [InlineData(LogSeverity.Verbose, LogLevel.Debug)]
    [InlineData(LogSeverity.Debug, LogLevel.Trace)]
    public void Maps_severity(LogSeverity severity, LogLevel expected)
    {
        Assert.Equal(expected, DiscordLogging.ToLogLevel(severity));
    }
}

public sealed class ErrorMessagesTests
{
    [Fact]
    public void Api_failure_names_the_api()
    {
        var message = ErrorMessages.ForException(new ExternalApiException("Open-Meteo", "HTTP 500"));

        Assert.Equal("I couldn't reach Open-Meteo right now. Please try again in a bit.", message);
    }

    [Fact]
    public void Rate_limit_says_to_wait()
    {
        var message = ErrorMessages.ForException(new ExternalApiException("the quotes service", "429", isRateLimited: true));

        Assert.Equal("The quotes service is getting too many requests right now. Try again in a few seconds.", message);
    }

    [Fact]
    public void Unexpected_exceptions_get_a_generic_message_without_details()
    {
        var message = ErrorMessages.ForException(new NullReferenceException("secret internals at Foo.Bar()"));

        Assert.Equal(ErrorMessages.Generic, message);
        Assert.DoesNotContain("Foo.Bar", message);
    }

    [Fact]
    public void Precondition_reason_is_passed_through()
    {
        Assert.Equal("Slow down!", ErrorMessages.ForError(InteractionCommandError.UnmetPrecondition, "Slow down!"));
    }

    [Theory]
    [InlineData(InteractionCommandError.UnknownCommand, ErrorMessages.UnknownCommand)]
    [InlineData(InteractionCommandError.ConvertFailed, ErrorMessages.BadInput)]
    [InlineData(InteractionCommandError.BadArgs, ErrorMessages.BadInput)]
    [InlineData(InteractionCommandError.ParseFailed, ErrorMessages.BadInput)]
    [InlineData(InteractionCommandError.Unsuccessful, ErrorMessages.Generic)]
    [InlineData(null, ErrorMessages.Generic)]
    public void Other_errors_map_to_friendly_text(InteractionCommandError? error, string expected)
    {
        Assert.Equal(expected, ErrorMessages.ForError(error, "internal reason"));
    }

    [Theory]
    [InlineData(3_000, "3s")]
    [InlineData(2_100, "3s")]
    [InlineData(200, "1s")]
    public void Cooldown_rounds_up_to_whole_seconds(int milliseconds, string expected)
    {
        Assert.Equal($"Slow down! You can use `/joke` again in {expected}.",
            ErrorMessages.Cooldown("joke", TimeSpan.FromMilliseconds(milliseconds)));
    }
}
