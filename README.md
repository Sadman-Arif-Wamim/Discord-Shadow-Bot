# Shadow Bot

A small, modern Discord bot with slash commands for jokes, trivia, weather and more. It's built on .NET 10 and Discord.Net, and every API it uses is free and needs no key.

[![CI](https://github.com/Sadman-Arif-Wamim/Discord-Shadow-Bot/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/Sadman-Arif-Wamim/Discord-Shadow-Bot/actions/workflows/ci.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

## Features

- **Slash commands only.** The bot needs no privileged intents. It only asks for the `Guilds` gateway intent.
- **Interactive trivia.** Answer with buttons. The first click wins, and the buttons lock after an answer or a 30-second timeout.
- **Weather anywhere.** Current conditions and a 3-day forecast, in metric or imperial units.
- **Works out of the box.** Every external API is free and keyless.
- **Resilient HTTP.** Typed `HttpClient`s with timeouts, retries and a circuit breaker through `Microsoft.Extensions.Http.Resilience`.
- **Friendly failures.** Errors are logged in full, and users get a short reply only they can see. Stack traces never reach a channel.
- **Per-user cooldowns** on commands that call external APIs.
- **Consistent embeds.** Every reply shares one color, footer and timestamp.
- **Instant dev loop.** In Development, commands register to your test server instantly. In Production they register globally.
- **Tested without Discord.** All logic lives in services that are unit-tested against canned JSON, with live smoke tests for each API.

## Commands

| Command | Options | Description |
|---|---|---|
| `/help` | — | Lists every command, generated from the registered commands. Only you can see the reply. |
| `/hello` | — | Says hello. |
| `/bye` | — | Says goodbye. |
| `/ping` | — | Shows the gateway latency. |
| `/about` | — | Shows the version, uptime, server count, runtime and a link to the source. |
| `/joke` | — | Tells a random safe-for-work joke. The punchline hides behind a spoiler. |
| `/bored` | — | Suggests something to do, with its type, group size and cost. |
| `/inspire` | — | Shares an inspirational quote. |
| `/trivia` | `category` *(optional, 24 categories)*, `difficulty` *(optional: easy, medium, hard)* | Asks a trivia question with answer buttons. |
| `/weather` | `city` *(required)*, `units` *(optional: metric or imperial, default metric)* | Shows current weather and a 3-day forecast. |
| `/zip` | `country` *(required, 2-letter code)*, `code` *(required)* | Looks up a postal code and lists the matching places. |

`/joke`, `/bored`, `/inspire`, `/trivia`, `/weather` and `/zip` have a per-user cooldown (5 seconds by default).

## Architecture

```mermaid
flowchart LR
    Host["Generic Host<br/>(DI, config, logging)"] --> Bot["DiscordBotService<br/>(login, command registration)"]
    Bot --> Handler["InteractionHandler<br/>(dispatch + central error replies)"]
    Handler --> IS["InteractionService"]
    IS --> Modules["Modules<br/>General · Fun · Lookup · Trivia"]
    Modules --> Services["Services & Formatting<br/>TriviaGame · CooldownTracker · embed builders"]
    Modules --> Clients["Typed API clients<br/>(resilience: timeout + retry)"]
    Clients --> APIs["Public APIs<br/>JokeAPI · Bored API · DummyJSON<br/>Open Trivia DB · Open-Meteo · Zippopotam.us"]
```

Modules stay thin. Each one defers the response, calls a client or service, and sends an embed built by a formatting class. API calls, parsing, game rules and embed building all live outside the modules, so they can be unit-tested without Discord.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A Discord account and a server where you can add bots

### 1. Create the Discord application

1. Open the [Discord Developer Portal](https://discord.com/developers/applications) and click **New Application**.
2. Under **Bot**, click **Reset Token** and copy the token. Keep it secret.
3. You don't need any privileged gateway intents. Leave all three off.

### 2. Invite the bot

Under **OAuth2 → URL Generator**, select the **`bot`** and **`applications.commands`** scopes. Open the generated URL and pick your server. It looks like this:

```
https://discord.com/oauth2/authorize?client_id=YOUR_APPLICATION_ID&scope=bot+applications.commands
```

Replies are sent as interaction responses, so the bot needs no extra channel permissions.

### 3. Set the token

The token is read only from the `Discord__Token` environment variable or from .NET user-secrets. It is never read from a committed file.

**User-secrets (recommended for development):**

```bash
dotnet user-secrets set "Discord:Token" "<your-bot-token>" --project src/ShadowBot
```

**Environment variable:**

```bash
# bash / zsh
export Discord__Token="<your-bot-token>"
```

```powershell
# PowerShell
$env:Discord__Token = "<your-bot-token>"
```

For instant command updates while developing, copy `src/ShadowBot/appsettings.example.json` to `src/ShadowBot/appsettings.Development.json` (git ignores it) and set `Discord:DevGuildId` to your test server's ID. To get the ID, turn on Developer Mode in Discord, right-click the server, and pick **Copy Server ID**.

### 4. Run

```bash
dotnet run --project src/ShadowBot
```

`dotnet run` uses the `Development` launch profile, which loads user-secrets and registers commands to `DevGuildId` if you set one. Once connected, the log shows `Bot ready as <your bot> in <n> guild(s)`.

### Run with Docker

```bash
docker build -t shadow-bot .
docker run -d --name shadow-bot --restart unless-stopped \
  -e Discord__Token="<your-bot-token>" \
  shadow-bot
```

The container runs as a non-root user in `Production`, so commands register globally. Global registration can take up to an hour to appear the first time.

## Configuration

Settings come from `appsettings.json`, `appsettings.{Environment}.json`, user-secrets (Development only) and environment variables, in increasing priority. In environment variables, `__` replaces `:`.

| Key | Environment variable | Required | Default | Description |
|---|---|---|---|---|
| `Discord:Token` | `Discord__Token` | **Yes** | — | Bot token. Env var or user-secrets only. The bot won't start without it. |
| `Discord:DevGuildId` | `Discord__DevGuildId` | No | *(none)* | Server ID for instant command registration. Used only in Development. |
| `Bot:CooldownSeconds` | `Bot__CooldownSeconds` | No | `5` | Per-user cooldown on commands that call external APIs, from 0 to 3600. `0` turns it off. |
| `Bot:RepositoryUrl` | `Bot__RepositoryUrl` | No | `https://github.com/Sadman-Arif-Wamim/Discord-Shadow-Bot` | Link shown by `/about`. Must be an absolute http(s) URL. |
| — | `DOTNET_ENVIRONMENT` | No | `Production` (`Development` under `dotnet run`) | Picks guild or global registration and whether user-secrets load. |
| `Logging:LogLevel:Default` | `Logging__LogLevel__Default` | No | `Information` | Standard .NET logging level. |

Invalid values stop startup with a clear message.

## Running tests

```bash
# Unit tests: no network, no Discord. This is what CI runs.
dotnet test --filter "Category!=Integration"

# Live API smoke tests: call each real public API once.
dotnet test --filter "Category=Integration"

# Everything
dotnet test
```

- **Unit tests** cover:
  - every API client, against canned JSON through a stubbed `HttpMessageHandler`, including error statuses, timeouts, network failures and empty or malformed bodies
  - the embed and button builders
  - trivia game rules and the 30-second timeout, using `FakeTimeProvider`
  - cooldowns and the central error handler
  - a composition test that loads the real modules and checks every command against Discord's registration limits
- **Integration tests** carry `Category=Integration`, so CI can skip them when a third-party API is having a bad day.

## Project structure

```
.
├── .github/
│   ├── dependabot.yml             # NuGet, GitHub Actions and Docker updates
│   └── workflows/ci.yml           # restore, build, unit tests, vulnerable-package check
├── src/ShadowBot/
│   ├── Clients/                   # typed HttpClients, one per external API
│   ├── Configuration/             # DiscordOptions, BotOptions
│   ├── Formatting/                # EmbedFactory and per-feature embed/button builders
│   ├── Infrastructure/            # host wiring, DiscordBotService, InteractionHandler,
│   │                              # cooldown precondition, error messages
│   ├── Modules/                   # thin slash-command modules
│   ├── Services/                  # TriviaGame, CooldownTracker, greetings, weather codes
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   ├── appsettings.example.json   # template for appsettings.Development.json
│   └── Program.cs
├── tests/ShadowBot.Tests/
│   ├── Clients/                   # API client parsing and failure tests
│   ├── Formatting/                # embed and button builder tests
│   ├── Services/                  # trivia, cooldown and helper tests
│   ├── Infrastructure/            # error handling, composition, Discord limits
│   ├── Integration/               # live API smoke tests (Category=Integration)
│   └── Helpers/                   # stub HTTP handler, fakes, canned JSON
├── Directory.Build.props          # shared build settings (nullable, warnings as errors)
├── Dockerfile
├── global.json                    # .NET 10 SDK and the test runner
└── ShadowBot.slnx
```

## Tech stack

.NET 10 · C# · Discord.Net 3.20 (WebSocket + Interactions) · Microsoft.Extensions.Hosting · Microsoft.Extensions.Http.Resilience (Polly) · System.Text.Json · xUnit v3 · GitHub Actions · Docker

## Credits

Shadow Bot relies on these free public APIs. Thank you to their maintainers.

| API | Used by | Link |
|---|---|---|
| JokeAPI | `/joke` | https://jokeapi.dev |
| Bored API | `/bored` | https://www.boredapi.com |
| DummyJSON (quotes) | `/inspire` | https://dummyjson.com/docs/quotes |
| Open Trivia DB | `/trivia` | https://opentdb.com (CC BY-SA 4.0) |
| Open-Meteo | `/weather` | https://open-meteo.com (CC BY 4.0) |
| Zippopotam.us | `/zip` | https://zippopotam.us |

Built with [Discord.Net](https://github.com/discord-net/Discord.Net).

## License

[MIT](LICENSE)
