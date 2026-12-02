using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Infrastructure;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Infrastructure;

/// <summary>The error path: log the full exception, reply with a short ephemeral embed.</summary>
public sealed class InteractionHandlerTests : IDisposable
{
    private readonly DiscordSocketClient _client = new();
    private readonly InteractionService _interactions;
    private readonly ListLogger<InteractionHandler> _logger = new();
    private readonly InteractionHandler _handler;

    public InteractionHandlerTests()
    {
        _interactions = new InteractionService(_client);
        _handler = new InteractionHandler(_client, _interactions, new ServiceCollection().BuildServiceProvider(), TestData.Embeds(), _logger);
    }

    public void Dispose()
    {
        _interactions.Dispose();
        _client.Dispose();
    }

    private static (IInteractionContext Context, Fake Interaction) Context<TInteraction>(bool hasResponded)
        where TInteraction : class, IDiscordInteraction
    {
        var (user, _) = Fake.Create<IUser>(new() { ["get_Id"] = 42UL });
        var (interaction, interactionFake) = Fake.Create<TInteraction>(new() { ["get_HasResponded"] = hasResponded, ["get_Id"] = 7UL });
        var (context, _) = Fake.Create<IInteractionContext>(new() { ["get_User"] = user, ["get_Interaction"] = interaction });
        return (context, interactionFake);
    }

    private static ICommandInfo Command(string name) => Fake.Create<ICommandInfo>(new() { ["get_Name"] = name }).Instance;

    [Fact]
    public async Task Success_does_nothing()
    {
        var (context, interaction) = Context<ISlashCommandInteraction>(hasResponded: false);

        await _handler.OnInteractionExecutedAsync(Command("joke"), context, ExecuteResult.FromSuccess());

        Assert.DoesNotContain(interaction.Calls, c => !c.Method.Name.StartsWith("get_", StringComparison.Ordinal));
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task Exception_is_logged_in_full_and_user_gets_friendly_ephemeral_reply()
    {
        var (context, interaction) = Context<ISlashCommandInteraction>(hasResponded: false);
        var exception = new ExternalApiException("JokeAPI", "unexpected status HTTP 500");

        await _handler.OnInteractionExecutedAsync(Command("joke"), context, ExecuteResult.FromError(exception));

        var log = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Error, log.Level);
        Assert.Same(exception, log.Exception);

        var respond = Assert.Single(interaction.CallsTo("RespondAsync"));
        Assert.True(Fake.Arg<bool>(respond, "ephemeral"));
        var embed = Fake.Arg<Embed>(respond, "embed")!;
        Assert.Equal("I couldn't reach JokeAPI right now. Please try again in a bit.", embed.Description);
        Assert.Equal(EmbedFactory.ErrorColor, embed.Color);
        Assert.DoesNotContain("HTTP 500", embed.Description);
    }

    [Fact]
    public async Task Deferred_slash_command_replaces_thinking_message_with_ephemeral_followup()
    {
        var (context, interaction) = Context<ISlashCommandInteraction>(hasResponded: true);

        await _handler.OnInteractionExecutedAsync(Command("weather"), context, ExecuteResult.FromError(new InvalidOperationException("boom")));

        var calls = interaction.Calls.Select(c => c.Method.Name).Where(n => !n.StartsWith("get_", StringComparison.Ordinal)).ToList();
        Assert.Equal(["DeleteOriginalResponseAsync", "FollowupAsync"], calls);
        var followup = interaction.CallsTo("FollowupAsync").Single();
        Assert.True(Fake.Arg<bool>(followup, "ephemeral"));
        Assert.Equal(ErrorMessages.Generic, Fake.Arg<Embed>(followup, "embed")!.Description);
    }

    [Fact]
    public async Task Component_interaction_keeps_its_message()
    {
        var (context, interaction) = Context<IComponentInteraction>(hasResponded: true);

        await _handler.OnInteractionExecutedAsync(Command("trivia:*:*"), context, ExecuteResult.FromError(new InvalidOperationException()));

        Assert.Empty(interaction.CallsTo("DeleteOriginalResponseAsync"));
        Assert.Single(interaction.CallsTo("FollowupAsync"));
    }

    [Fact]
    public async Task Unmet_precondition_shows_its_reason_and_logs_at_debug()
    {
        var (context, interaction) = Context<ISlashCommandInteraction>(hasResponded: false);

        await _handler.OnInteractionExecutedAsync(Command("joke"), context, PreconditionResult.FromError("Slow down! You can use `/joke` again in 3s."));

        var respond = Assert.Single(interaction.CallsTo("RespondAsync"));
        Assert.Equal("Slow down! You can use `/joke` again in 3s.", Fake.Arg<Embed>(respond, "embed")!.Description);
        Assert.Equal(LogLevel.Debug, Assert.Single(_logger.Entries).Level);
    }

    [Fact]
    public async Task Failure_to_send_the_reply_is_logged_not_thrown()
    {
        var (user, _) = Fake.Create<IUser>(new() { ["get_Id"] = 42UL });
        var (interaction, _) = Fake.Create<ISlashCommandInteraction>(new()
        {
            ["get_HasResponded"] = false,
            ["RespondAsync"] = Task.FromException(new TimeoutException("Discord unreachable")),
        });
        var (context, _) = Fake.Create<IInteractionContext>(new() { ["get_User"] = user, ["get_Interaction"] = interaction });

        await _handler.OnInteractionExecutedAsync(Command("joke"), context, ExecuteResult.FromError(new InvalidOperationException()));

        Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Warning && e.Exception is TimeoutException);
    }
}
