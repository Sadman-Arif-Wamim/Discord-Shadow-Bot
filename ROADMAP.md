# Shadow Bot: v1 Roadmap

## Goal

A small, modern Discord bot that is easy to read and works. v1 is about showing clean .NET practice: async code done right, dependency injection, config, tests and CI. It is not about having a lot of features.

## Decisions (already made, don't revisit)

- **Runtime:** .NET 10 (current LTS) with an SDK-style csproj. Drop .NET Framework 4.8, packages.config and App.config.
- **Hosting:** Generic Host (`Microsoft.Extensions.Hosting`) for DI, config and logging.
- **Commands:** slash commands only, through Discord.Net's `InteractionService`. Remove the `s!` prefix handler so the bot doesn't need the privileged MessageContent intent.
- **Discord.Net:** latest stable 3.x.
- **Secrets:** read the bot token from an environment variable, or from user-secrets in development. Never from a committed file. Ship `appsettings.example.json` as a template.
- **External APIs:** use only free APIs that need no key, so the bot works out of the box.

## Command set for v1

| Command | Status | Action |
|---|---|---|
| `/help` | works | Port. Generate the list from registered commands, not hard-coded text |
| `/hello` | works | Port. Fix reply grammar |
| `/bye` | works | Port. Fix reply grammar |
| `/joke` | works | Port |
| `/bored` | works | Port |
| `/zip` | works | Port |
| `/weather <city>` | broken (Heroku 404) | Rewrite on Open-Meteo (geocoding + forecast, no key) |
| `/trivia` | broken (placeholder key) | Rewrite on Open Trivia DB (no key). Answers as buttons; reveal the result on click |
| `/inspire` | broken (placeholder key) | Rewrite on a keyless quotes API. If none is reliable, remove the command |

## Code quality rules

- Async all the way down. No `.Result` or `.Wait()`.
- `IHttpClientFactory` with typed clients, one per external API. No `new HttpClient()` per request.
- Errors: log the full exception with `ILogger`, and reply to the user with a short friendly ephemeral message. Never post stack traces to a channel.
- Remove unused packages (MySql.Data, RestSharp, ASP.NET WebPages/Razor, BouncyCastle, old System.Text.Encodings.Web), unused usings, unused variables and commented-out blocks.
- Delete `Miscelleneous/Learning.txt`. History stays as is; nothing sensitive was ever committed.
- `dotnet list package --vulnerable` reports nothing.

## Phases (one branch, one commit or PR per phase)

1. **Migrate.** SDK-style .NET 10 project, Generic Host, config and token loading, logging. Token loads from env var or user-secrets, and startup fails with a clear message when it is missing. Builds with `dotnet build`.
2. **Slash commands.** Add `InteractionService`, register commands, port the six working commands. Remove the prefix handler.
3. **HTTP and errors.** Typed HttpClients, async cleanup, central error handling with friendly replies.
4. **Fix broken commands.** Weather, trivia (with buttons) and inspire, per the table above.
5. **Tests and CI.** xUnit project. Test API-client parsing against canned JSON (mocked `HttpMessageHandler`) and any formatting logic. GitHub Actions workflow runs restore, build and test on push and PR.
6. **Docs and cleanup.** README, `.editorconfig`, `.gitignore` check, optional Dockerfile.

## Verification

There is no Discord token on the dev machine and v1 is not run against a live Discord server. A change counts as verified when all three of these pass:

1. **Build:** `dotnet build` with 0 warnings.
2. **Unit tests:** every API client tested against canned JSON with a mocked `HttpMessageHandler` (success, error status, timeout, empty and malformed responses), plus the embed, button and message builders. Command modules stay thin so all logic is testable without Discord.
3. **Live API smoke tests:** one integration test per external API that calls the real endpoint and parses the response. They carry the `Category=Integration` trait so CI can skip them if the network is flaky.

`dotnet list package --vulnerable` must also be clean. Behaviour that only exists inside Discord (command registration, button clicks, ephemeral replies) is covered by unit tests of the builders but is not exercised end to end.

## README must include

- One-line description (no screenshots)
- Command table
- Setup: create the app in the Discord Developer Portal, invite with the `bot` and `applications.commands` scopes, set the token env var, `dotnet run`
- How to run tests
- Tech stack line and CI badge

## Out of scope for v1

Database, music, moderation, web dashboard, multi-language support, sharding.

## Done when

- [x] `dotnet build` and `dotnet test` pass on a clean clone
- [ ] CI is green on main
- [x] Every command's logic is covered by unit tests, and every external API passes a live smoke test
- [x] No vulnerable packages and no unused dependencies
- [x] README complete
- [ ] Repo description and topics set on GitHub
