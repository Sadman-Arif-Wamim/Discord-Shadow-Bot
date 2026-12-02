using Microsoft.Extensions.Hosting;
using ShadowBot.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddShadowBot(builder.Configuration);
await builder.Build().RunAsync();
