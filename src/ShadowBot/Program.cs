using Discord;
using Discord.Commands;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ShadowBot.Configuration;
using ShadowBot.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddOptions<DiscordOptions>()
    .Bind(builder.Configuration.GetSection(DiscordOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Token),
        "Discord bot token is missing. Set the Discord__Token environment variable or run: dotnet user-secrets set \"Discord:Token\" \"<token>\"")
    .ValidateOnStart();

builder.Services.AddSingleton(new DiscordSocketClient(new DiscordSocketConfig
{
    GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildMessages | GatewayIntents.DirectMessages,
}));
builder.Services.AddSingleton<CommandService>();
builder.Services.AddHostedService<DiscordBotService>();

await builder.Build().RunAsync();
