using Discord.Interactions;
using ShadowBot.Clients;
using ShadowBot.Formatting;
using ShadowBot.Infrastructure;

namespace ShadowBot.Modules;

public sealed class LookupModule(
    ZipClient zips,
    LookupReplies replies) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("zip", "Look up a postal code")]
    [UserCooldown]
    public async Task ZipAsync(
        [Summary("country", "Two-letter country code, like US, GB or DE"), MinLength(2), MaxLength(2)] string country,
        [Summary("code", "The postal or ZIP code"), MinLength(1), MaxLength(10)] string code)
    {
        await DeferAsync();
        var lookup = await zips.LookupAsync(country, code);
        await FollowupAsync(embed: lookup is null ? replies.ZipNotFound(country, code) : replies.Zip(lookup));
    }
}
