# ASFPlus

A plugin for [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm) that combines bot management with CS item inventory forwarding. It merges the former `BotManager.Plugin` and `CSInventory.Plugin` into a single ASF plugin, **ASFPlus**.

## Features

- **Bot management REST API**: enable, disable, list status, and query the enabled state of bots via ASF's IPC interface.
- **Farming status API**: authenticated batch endpoint (`POST /Api/BotManager/FarmingStatus`) returning structured per-bot farming state, remaining-work counts, current games, and plugin-observed transition timestamps — no localized `status` text parsing needed on the client.
- **CS item detection** in bot inventories after trade offers.
- **Startup scan** of bot CS inventory when the bot logs on.
- **Per-bot opt-in** via the `SendCSItems` JSON property (default: `false`).
- **Explicit state logging** so you can confirm forwarding is on or off at a glance.
- **Badge crafting command**: craft all of a bot's craftable Steam badges for 100 XP each and profile level-ups.
- **Badge crafting API**: authenticated ASF IPC endpoint (`POST /Api/BadgeCrafting/Craft`) returning structured crafted/attempted/rejected counts.
- **Profile privacy commands**: set a bot's Inventory or Game Details privacy to Public or Private so their inventories can be viewed publicly.
- **Friend invite and status commands**: invite a numeric SteamID as a Steam friend from a bot and query a bot's current friend relationship (useful before trade offers).
- **Automatic updates** via GitHub releases.

## Installation

1. Download the latest release from [Releases](https://github.com/candelacode/ASFPlus/releases)
2. Extract the contents to ASF's `plugins/ASFPlus/` directory
3. Restart ASF

## Bot management API

The plugin exposes endpoints on ASF's IPC interface under the `BotManager` route:

#### Enable Bot

```
POST /Api/BotManager/Enable?botName={botName}
```

Extracts a bot's configuration archive to make it active.

**Response:**
- `200 OK`: Bot enabled successfully
- `400 Bad Request`: Bot name is required
- `500 Internal Server Error`: Error occurred

#### Disable Bot

```
POST /Api/BotManager/Disable?botName={botName}
```

Archives a bot's configuration files to deactivate it.

**Response:**
- `200 OK`: Bot disabled successfully
- `400 Bad Request`: Bot name is required
- `500 Internal Server Error`: Error occurred

#### Check Bot Enabled

```
GET /Api/BotManager/IsEnabled/{botName}
```

Returns whether a specific bot is enabled or disabled.

**Response:**
```json
{
  "success": true,
  "result": true
}
```

- `200 OK`: Returns `true` if enabled, `false` if disabled
- `400 Bad Request`: Bot name is required
- `404 Not Found`: Bot not found
- `500 Internal Server Error`: Error occurred

#### Get Bot Status

```
GET /Api/BotManager/Status
```

Returns a list of all bots with their status.

**Response:**
```json
{
  "success": true,
  "result": {
    "enabled": ["Bot1", "Bot2"],
    "disabled": ["Bot3"]
  }
}
```

#### Get Farming Status

```
POST /Api/BotManager/FarmingStatus
Content-Type: application/json

{ "botNames": ["Bot1", "Bot2"] }
```

Returns one structured farming-state entry per requested bot in a single response: loaded/connected flags, farming state (`Farming`, `Idle`, `Paused`, `NotConnected`, or `NotLoaded` for unknown/archived bots), queue and remaining-work counts, currently farming games, and plugin-observed transition timestamps (`stateSinceUtc`, loaded/logged-on/disconnected, farming started/stopped/finished, and whether the last finish farmed anything). An `Idle` bot whose last finish farmed nothing with an empty queue has nothing to farm; an `Idle` bot with queued games is between farming recalculations. The query is read-only and never starts or stops farming.

**Response:**
```json
{
  "success": true,
  "result": {
    "Bot1": {
      "botName": "Bot1",
      "loaded": true,
      "connectedAndLoggedOn": true,
      "farmingState": "Farming",
      "nowFarming": true,
      "paused": false,
      "queueSize": 3,
      "gamesRemaining": 3,
      "cardsRemaining": 7,
      "currentGames": [{ "appId": 123, "gameName": "Example", "cardsRemaining": 2, "hoursPlayed": 1.5 }],
      "stateSinceUtc": "2027-01-01T10:00:00Z",
      "loadedAtUtc": "2027-01-01T09:55:00Z",
      "lastLoggedOnUtc": "2027-01-01T09:56:00Z",
      "lastDisconnectedUtc": null,
      "lastFarmingStartedUtc": "2027-01-01T10:00:00Z",
      "lastFarmingStoppedUtc": null,
      "lastFarmingFinishedUtc": null,
      "lastFinishedFarmedSomething": null
    }
  }
}
```

- `200 OK`: One entry per requested bot (unknown/archived names report `NotLoaded`)
- `400 Bad Request`: Bot names are required, or a bot name is invalid
- `500 Internal Server Error`: Error occurred

### Example usage

```bash
curl -X POST "http://localhost:1242/Api/BotManager/Enable?botName=MyBot"
curl -X POST "http://localhost:1242/Api/BotManager/Disable?botName=MyBot"
curl "http://localhost:1242/Api/BotManager/IsEnabled/MyBot"
curl "http://localhost:1242/Api/BotManager/Status"
curl -X POST "http://localhost:1242/Api/BotManager/FarmingStatus" -H "Content-Type: application/json" -d '{"botNames":["MyBot"]}'
```

## Bot config API

The plugin also owns ASF bot-config file operations under `/Api/BotConfig`. SteamTools uses these routes instead of choosing a local config directory. They are domain-specific; no general filesystem endpoint is exposed.

All `/Api` requests pass through ASF's existing IPC authentication middleware. When `IPCPassword` is configured, send it in the `Authentication` header. Never place credentials in a query string. When no IPC password is configured, ASF applies its loopback/network policy.

#### List config templates

```
GET /Api/BotConfig/Templates
```

Returns bot templates sorted by name; the global `ASF.json` is excluded. Each item carries `botName` and the template `json` used by the existing create-config flow. Template JSON can contain credentials; do not log or share the response.

#### Create a bot config

```
POST /Api/BotConfig/Create
Content-Type: application/json

{
  "botName": "new-bot",
  "templateBotName": "template-bot",
  "steamPassword": "..."
}
```

The endpoint creates the same allow-listed properties and defaults as the SteamTools flow, and refuses to overwrite an existing `.json` or `.zip` config. The success envelope's `result` contains `changed`, `message`, and the created JSON for compatibility with the existing SteamTools response. That JSON contains the new bot's password; do not log it.

#### Resolve config status

```
POST /Api/BotConfig/Status
Content-Type: application/json

{ "botNames": ["bot1", "bot2"] }
```

The result contains only `statuses` keyed by requested bot name (`Configured`, `Zipped`, or `NotConfigured`). It carries no filesystem path. JSON config takes precedence if both JSON and ZIP files exist.

#### Inspect level-up config

```
POST /Api/BotConfig/LevelUp/Inspect
Content-Type: application/json

{ "botName": "bot1" }
```

Returns `exists`, `isValidJson`, `hasSendCSItems`, and nullable `sendCSItems` metadata. It never returns the complete config JSON or credentials.

#### Update level-up preferences

```
PUT /Api/BotConfig/LevelUp/Preferences
Content-Type: application/json

{
  "botName": "bot1",
  "farmingPreferences": 0,
  "tradingPreferences": 1,
  "sendCSItems": null,
  "lootableTypes": null
}
```

Only `FarmingPreferences`, `TradingPreferences`, `SendCSItems`, and `LootableTypes` are managed; unrelated properties are preserved. A null `tradingPreferences` removes that property; null `sendCSItems` and `lootableTypes` leave their current values unchanged. Repeating an already-applied update succeeds without rewriting the config.

Expected failures use ASF `GenericResponse` envelopes: invalid input/template is `400`, config conflict is `409`, invalid/missing level-up config is `422`, and unavailable config storage is `503`.

## CS item forwarding

Add the per-bot `SendCSItems` property to each bot's JSON configuration:

```json
{
  "SendCSItems": true
}
```

- `SendCSItems` (bool, optional, **default: `false`**): set to `true` to forward CS items from that bot to its master account. When the property is absent, forwarding is off and the plugin stays silent about the config. When the property is explicitly set, the plugin logs `SendCSItems is enabled.` or `SendCSItems is disabled.` once per relevant event so you can confirm the effective state.

When CS items appear in a bot's inventory, the plugin sends a trade offer containing those items to the bot's configured master account. Two paths cover the common cases:

- **Startup**: when a bot finishes logging on, the plugin does a one-time scan of its CS inventory and forwards any items found. Reconnects do not re-trigger the scan.
- **Trade results**: after a bot processes a trade offer, any CS items it received are forwarded.

If the bot's master is the bot itself, or no master is configured, the plugin logs a warning and skips the trade. Items explicitly reported as non-tradable are excluded from the offer and logged (if none remain tradable, no offer is sent). If `SendInventory` fails, the plugin logs the error and does not retry.

## Badge crafting

Send the `CRAFTBADGE` command (aliases: `CRAFTBADGES`, `CB`) to a bot to craft every badge it is able to craft:

```
CRAFTBADGE
```

Crafting repeats levels of the same game as long as complete card sets remain (normal badges up to level 5, foil badges once). Optionally pass a number to craft at most that many badges across games (e.g. `CRAFTBADGE 2` crafts up to 2 confirmed badges; if fewer are available, all available are crafted):

```
CRAFTBADGE 2
```

Requires **Master** access. Each successfully crafted badge grants the bot's Steam profile 100 XP, and crafting enough badges can level the profile up. Note that crafting consumes the badge's card drops.

A craft attempt rejected by Steam (for example, HTTP 500 when a game runs out of complete card sets) is retired as target exhaustion in one request without repeating the rejected request or logging per-retry warnings. Each run logs one summary line with crafted, attempted, and rejected counts; cancelling the operation stops remaining attempts.

**Responses:**
- `<botName> Crafted X/Y badge(s) successfully.` - reported after the attempts complete; `X` is the number of crafts confirmed by Steam and `Y` is the number of craft attempts made (including rejected attempts).
- `<botName> Error: No craftable badges found.` - the bot has nothing craftable.
- `<botName> Error: Bot is not connected.` - the bot is not connected and logged on.
- `<botName> Error: Failed to fetch craftable badges (network error).` - the badges page could not be fetched.
- `<botName> Error: Invalid badge count.` - a count was given but it is not a positive number (e.g. `0`, `-1`, `abc`); no badges were crafted.

### Badge crafting API

Automation can call the authenticated ASF IPC endpoint and receive structured counts instead of parsing command text:

```
POST /Api/BadgeCrafting/Craft
Content-Type: application/json

{ "botName": "bot1", "count": 30 }
```

`count` is optional; omit it to craft every available badge. The response envelope's `result` contains `crafted`, `attempted`, `rejected`, and `message`. Rejected attempts are included in `attempted` and reported separately. The endpoint resolves the exact loaded bot name (no wildcard expansion), requires the bot to be connected and logged on, and maps failures: invalid input/count `400`, unknown/unloaded bot `404`, bot not connected `409`, badges page fetch failure `503`. Partial successes and no-craftable-badge results return `200` with their counts. All `/Api` routes use ASF IPC authentication; cancelling the request stops new craft attempts.

## Profile privacy

Set a bot's Steam **Inventory** privacy to Public or Private so its inventory can be inspected on the Steam Community website:

```
SETINVPRIVACY <botName> public
SETINVPRIVACY <botName> private
```

Alias: `INVPRIVACY`. Set a bot's Steam **Game Details** (owned games) privacy instead:

```
SETGAMEDETAILSPRIVACY <botName> public
SETGAMEDETAILSPRIVACY <botName> private
```

Alias: `GAMEDETAILSPRIVACY`.

Requires **Master** access. Only the targeted setting changes; all other privacy settings (Profile, Playtime, Friends List, Inventory Gifts, comment permission) are left untouched. Because Steam requires a child setting to be no more public than its parent, requesting `public` for a bot whose Profile is Private or Friends Only also raises the Profile to Public so the change succeeds. Sending `private` never changes the Profile.

**Responses:**
- `<botName> Inventory privacy set to Public.` / `<botName> Game Details privacy set to Private.` — the change succeeded.
- `<botName> Failed to change Inventory privacy.` — Steam rejected the request or a network error occurred.
- `<botName> Failed to read current privacy settings.` — the current settings page or embedded privacy configuration could not be fetched or parsed; no setting was changed.
- `<botName> Bot is not connected.` — the target bot is not connected and logged on.
- `<botName> Bot not found.` — the named bot does not exist.
- `<botName> Usage: SETINVPRIVACY <botName> <public|private>` — missing bot name or an invalid value (anything other than `public`/`private`); nothing was changed.

Public Inventory and Game Details attempts also write one info-level console log per target bot, such as `bot1: Inventory privacy Public change succeeded.` or a message identifying an unavailable target, read failure, or rejected change. Private requests do not produce public-outcome logs.

## Friend invite

Send the `ADDFRIEND` command to make a bot invite a numeric SteamID as a Steam friend (used to friend the steam-cards-bot account before trade offers):

```
ADDFRIEND <botName> <steamId>
```

Requires **Master** access. The plugin checks first: when the SteamID is already a friend (or an invite is pending), no duplicate invite is sent. Replies follow the `<botName> OK` / `<botName> Error: <reason>` contract so automation can parse them. Unknown or unloaded targets are reported under the requested bot name (not the receiving bot), so callers can attribute failures correctly.

**Responses:**
- `<botName> OK` - the invite was sent.
- `<botName> OK (already friends)` - already friends (or invite pending); nothing was sent.
- `<botName> Error: <reason>` - the invite could not be sent (including self-invite attempts).
- `<botName> Error: Bot is not connected.` - the target bot is not connected and logged on.
- `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` - the named bot does not exist or is not loaded in ASF (for example, missing or disabled/zipped configuration).
- `<botName> Usage: ADDFRIEND <botName> <steamId>` - missing bot name or a missing/non-numeric SteamID; nothing was sent.

### Friend status

Send the `FRIENDSTATUS` command to query the target bot's current Steam friend relationship for a numeric SteamID without changing any friend state:

```
FRIENDSTATUS <botName> <steamId>
```

Requires **Master** access. Bot resolution and argument validation match `ADDFRIEND`.

**Responses:**
- `<botName> <Relationship>` - the current relationship token: `Friend`, `RequestInitiator` (outgoing invite pending), `RequestRecipient` (incoming request pending), `None`, `Blocked`, `Ignored`, `Suggested`, or `Unknown`. This command is read-only: it never sends or accepts friend requests.
- `<botName> Error: <reason>` - the relationship could not be read (including unexpected Steam errors).
- `<botName> Error: Bot is not connected.` - the target bot is not connected and logged on.
- `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` - the named bot does not exist or is not loaded in ASF.
- `<botName> Usage: FRIENDSTATUS <botName> <steamId>` - missing bot name or a missing/non-numeric/zero SteamID; no relationship is reported.

## Automatic updates

To allow ASF to auto-update this plugin, add it to your ASF global config (`globalConfig.json`). The default `PluginsUpdateMode` (`Whitelist`) updates exactly the plugins listed, so this is enough:

```json
{
  "PluginsUpdateList": {
    "ASFPlus": true
  }
}
```

When a new `vX.Y.Z.W` release is published, ASF downloads the matching asset from the latest release (`ASFPlus-V7.zip` on ASF 7, `ASFPlus-V6.zip` on ASF 6), replaces the binaries in `plugins/ASFPlus/`, and restarts.

> **Upgrading from BotManager.Plugin or CSInventory.Plugin?** Update the `PluginsUpdateList` key from the old plugin names to `ASFPlus`, and reinstall as `plugins/ASFPlus/`. The `/Api/BotManager` endpoints and `SendCSItems` config behave exactly as before.

## Building

Requires the .NET 11.0 SDK and Git.

```bash
git clone --recursive https://github.com/candelacode/ASFPlus.git
cd ASFPlus
dotnet build -c Release
# or
build.bat
```

The compiled plugin is at `ASFPlus/bin/Release/net11.0/ASFPlus.dll`.

## Project layout

```
ASFPlus/
├── ASFPlus/                    # Plugin source
│   ├── ASFPlus.cs              # Entry point - ASF lifecycle + monitoring + updates
│   ├── CSBotConfig.cs          # SendCSItems config parser (pure)
│   ├── CSItemUtilities.cs      # CS item filtering, master-account evaluation
│   ├── CSItemForwarder.cs      # Startup scan + trade-offer forwarding
│   ├── BotManagementService.cs # Bot enable/disable/status logic
│   ├── BotManagerController.cs # /Api/BotManager REST API
│   ├── BotConfigApiModels.cs, BotConfigController.cs, BotConfigService.cs, BotConfigRequestValidator.cs, AsfConfigDirectory.cs # /Api/BotConfig
│   ├── BadgeCraftingCommand.cs, BadgeCraftingWebRequest.cs, BadgeCraftingHtmlParser.cs # CRAFTBADGE command + scraping
│   ├── BadgeCraftingController.cs, BadgeCraftingEndpointService.cs, BadgeCraftingApiModels.cs # /Api/BadgeCrafting
│   ├── PrivacyCommand.cs, PrivacyWebRequest.cs, PrivacyHtmlParser.cs # SETINVPRIVACY / SETGAMEDETAILSPRIVACY commands + scraping
│   ├── FriendInviteCommand.cs  # ADDFRIEND / FRIENDSTATUS friend commands
│   └── ASFPlus.csproj
├── ASFPlus.Tests/              # xUnit unit tests
├── ArchiSteamFarm/             # ASF source (git submodule)
├── Directory.Build.props       # Version + signing settings
├── Directory.Packages.props
└── ASFPlus.slnx
```

For the per-file layout, plugin interface details, the release workflow, and contributor notes, see [architecture.md](architecture.md).

## Contributing

Contributions are welcome — please open a Pull Request.

## License

Apache License 2.0 — see [LICENSE.txt](LICENSE.txt).

## Acknowledgments

- [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm)
- [ASF-PluginTemplate](https://github.com/JustArchiNET/ASF-PluginTemplate)
