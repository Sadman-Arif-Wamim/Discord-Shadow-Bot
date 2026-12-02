using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShadowBot.Configuration;
using ShadowBot.Infrastructure;
using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Infrastructure;

public sealed class UserCooldownAttributeTests
{
    private static IInteractionContext ContextFor(ulong userId) =>
        Fake.Create<IInteractionContext>(new() { ["get_User"] = Fake.Create<IUser>(new() { ["get_Id"] = userId }).Instance }).Instance;

    private static ICommandInfo Command(string name) => Fake.Create<ICommandInfo>(new() { ["get_Name"] = name }).Instance;

    private static ServiceProvider Services(int cooldownSeconds, TimeProvider time) =>
        new ServiceCollection()
            .AddSingleton(new CooldownTracker(time))
            .AddSingleton(Options.Create(new BotOptions { CooldownSeconds = cooldownSeconds }))
            .BuildServiceProvider();

    [Fact]
    public async Task Second_use_within_cooldown_fails_with_friendly_reason()
    {
        var time = TestData.Time();
        using var services = Services(5, time);
        var attribute = new UserCooldownAttribute();

        var first = await attribute.CheckRequirementsAsync(ContextFor(1), Command("joke"), services);
        time.Advance(TimeSpan.FromSeconds(1));
        var second = await attribute.CheckRequirementsAsync(ContextFor(1), Command("joke"), services);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Equal(InteractionCommandError.UnmetPrecondition, second.Error);
        Assert.Equal("Slow down! You can use `/joke` again in 4s.", second.ErrorReason);
    }

    [Fact]
    public async Task Other_users_are_not_affected()
    {
        using var services = Services(5, TestData.Time());
        var attribute = new UserCooldownAttribute();

        await attribute.CheckRequirementsAsync(ContextFor(1), Command("joke"), services);

        Assert.True((await attribute.CheckRequirementsAsync(ContextFor(2), Command("joke"), services)).IsSuccess);
    }

    [Fact]
    public async Task Zero_seconds_disables_the_cooldown()
    {
        using var services = Services(0, TestData.Time());
        var attribute = new UserCooldownAttribute();

        await attribute.CheckRequirementsAsync(ContextFor(1), Command("joke"), services);

        Assert.True((await attribute.CheckRequirementsAsync(ContextFor(1), Command("joke"), services)).IsSuccess);
    }
}
