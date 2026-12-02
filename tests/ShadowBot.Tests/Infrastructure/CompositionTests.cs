using System.Reflection;
using System.Text.RegularExpressions;
using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ShadowBot.Clients;
using ShadowBot.Infrastructure;
using ShadowBot.Modules;
using ShadowBot.Services;

namespace ShadowBot.Tests.Infrastructure;

/// <summary>
/// Builds the real host and loads the real modules, without connecting to Discord. This
/// catches wiring mistakes and command definitions Discord would reject at registration.
/// </summary>
public sealed partial class CompositionTests
{
    public static readonly string[] ExpectedCommands =
        ["about", "bored", "bye", "hello", "help", "inspire", "joke", "ping", "trivia", "weather", "zip"];

    public static readonly string[] CooldownCommands = ["bored", "inspire", "joke", "trivia", "weather", "zip"];

    internal static IHost BuildHost(Dictionary<string, string?> config, string environment = "Production")
    {
        // DisableDefaults keeps real env vars and user-secrets (a real token) out of the tests.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true,
            EnvironmentName = environment,
        });
        builder.Configuration.AddInMemoryCollection(config);
        builder.Services.AddLogging();
        builder.Services.AddShadowBot(builder.Configuration);
        return builder.Build();
    }

    internal static IHost BuildValidHost() => BuildHost(new() { ["Discord:Token"] = "test-token" });

    private static async Task<InteractionService> LoadModulesAsync(IHost host)
    {
        var interactions = host.Services.GetRequiredService<InteractionService>();
        await interactions.AddModulesAsync(typeof(GeneralModule).Assembly, host.Services);
        return interactions;
    }

    [Fact]
    public void Container_resolves_every_service_and_api_client()
    {
        using var host = BuildValidHost();

        Assert.NotNull(host.Services.GetRequiredService<IEnumerable<IHostedService>>().OfType<DiscordBotService>().Single());
        Assert.NotNull(host.Services.GetRequiredService<InteractionHandler>());
        Assert.NotNull(host.Services.GetRequiredService<JokeClient>());
        Assert.NotNull(host.Services.GetRequiredService<BoredClient>());
        Assert.NotNull(host.Services.GetRequiredService<ZipClient>());
        Assert.NotNull(host.Services.GetRequiredService<WeatherClient>());
        Assert.NotNull(host.Services.GetRequiredService<TriviaClient>());
        Assert.NotNull(host.Services.GetRequiredService<QuoteClient>());
        Assert.NotNull(host.Services.GetRequiredService<TriviaGame>());
    }

    [Fact]
    public async Task All_expected_slash_commands_are_registered()
    {
        using var host = BuildValidHost();
        var interactions = await LoadModulesAsync(host);

        Assert.Equal(ExpectedCommands, interactions.SlashCommands.Select(c => c.Name).Order());
        Assert.Contains(interactions.ComponentCommands, c => c.Name == "trivia:*:*");
    }

    [Fact]
    public async Task Commands_that_call_external_apis_have_a_cooldown()
    {
        using var host = BuildValidHost();
        var interactions = await LoadModulesAsync(host);

        var withCooldown = interactions.SlashCommands
            .Where(c => c.Preconditions.OfType<UserCooldownAttribute>().Any())
            .Select(c => c.Name)
            .Order();
        Assert.Equal(CooldownCommands, withCooldown);
    }

    [Fact]
    public async Task Help_catalog_matches_registered_commands()
    {
        using var host = BuildValidHost();
        var interactions = await LoadModulesAsync(host);

        var catalog = CommandCatalog.From(interactions.SlashCommands);

        Assert.Equal(ExpectedCommands, catalog.Select(c => c.Name));
        var weather = catalog.Single(c => c.Name == "weather");
        Assert.Equal([new OptionSummary("city", "City name, like London or Tokyo", true), new OptionSummary("units", "Metric (°C, km/h) or imperial (°F, mph)", false)], weather.Options);
    }

    [Fact]
    public async Task Command_payloads_fit_discords_limits()
    {
        using var host = BuildValidHost();
        var interactions = await LoadModulesAsync(host);

        foreach (var command in interactions.SlashCommands)
        {
            var props = ToProperties(command);
            Assert.Matches(NamePattern(), props.Name.Value);
            Assert.InRange(props.Description.Value.Length, 1, 100);

            var options = props.Options.GetValueOrDefault() ?? [];
            Assert.True(options.Count <= 25, $"/{command.Name} has too many options");
            foreach (var option in options)
            {
                Assert.Matches(NamePattern(), option.Name);
                Assert.InRange(option.Description.Length, 1, 100);
                Assert.True((option.Choices?.Count ?? 0) <= 25, $"/{command.Name} {option.Name} has too many choices");
            }
        }
    }

    [Fact]
    public async Task Trivia_and_weather_options_offer_choices()
    {
        using var host = BuildValidHost();
        var interactions = await LoadModulesAsync(host);

        var trivia = ToProperties(interactions.SlashCommands.Single(c => c.Name == "trivia")).Options.Value;
        Assert.Equal(25, trivia.Single(o => o.Name == "category").Choices.Count);
        Assert.Equal(["Any difficulty", "Easy", "Medium", "Hard"], trivia.Single(o => o.Name == "difficulty").Choices.Select(c => c.Name));

        var weather = ToProperties(interactions.SlashCommands.Single(c => c.Name == "weather")).Options.Value;
        Assert.Equal(["Metric (°C, km/h)", "Imperial (°F, mph)"], weather.Single(o => o.Name == "units").Choices.Select(c => c.Name));
    }

    [Fact]
    public async Task Missing_token_fails_on_start_with_a_clear_message()
    {
        using var host = BuildHost([]);

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains("Discord__Token", ex.Message);
    }

    [Theory]
    [InlineData("Bot:CooldownSeconds", "-1")]
    [InlineData("Bot:CooldownSeconds", "9999")]
    [InlineData("Bot:RepositoryUrl", "not a url")]
    public async Task Invalid_bot_options_fail_on_start(string key, string value)
    {
        using var host = BuildHost(new() { ["Discord:Token"] = "test-token", [key] = value });

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Uses the same internal converter InteractionService uses when it registers commands,
    /// so the test sees the real payload (including enum choices).
    /// </summary>
    private static SlashCommandProperties ToProperties(SlashCommandInfo command)
    {
        var util = typeof(InteractionService).Assembly.GetType("Discord.Interactions.ApplicationCommandRestUtil", throwOnError: true)!;
        var method = util.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(m => m.Name == "ToApplicationCommandProps" && m.GetParameters() is [{ ParameterType: var type }] && type == typeof(SlashCommandInfo));
        return (SlashCommandProperties)method.Invoke(null, [command])!;
    }

    [GeneratedRegex(@"^[-_\p{Ll}\p{N}]{1,32}$")]
    private static partial Regex NamePattern();
}
