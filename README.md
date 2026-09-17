# ASFPlus

A plugin for [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm) that combines bot management with CS item inventory forwarding. It merges the former `BotManager.Plugin` and `CSInventory.Plugin` into a single ASF plugin, **ASFPlus**.

## Features

- **Bot management REST API**: enable, disable, list status, and query the enabled state of bots via ASF's IPC interface.
- **CS item detection** in bot inventories after trade offers.
- **Startup scan** of bot CS inventory when the bot logs on.
- **Per-bot opt-in** via the `SendCSItems` JSON property (default: `false`).
- **Explicit state logging** so you can confirm forwarding is on or off at a glance.
- **Badge crafting command**: craft all of a bot's craftable Steam badges for 100 XP each and profile level-ups.
- **Profile privacy commands**: set a bot's Inventory or Game Details privacy to Public or Private so their inventories can be viewed publicly.
- **Automatic updates** via GitHub releases.

## Installation

1. Download the latest release from [Releases](https://github.com/jcarloscandela/ASFPlus/releases)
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

### Example usage

```bash
curl -X POST "http://localhost:1242/Api/BotManager/Enable?botName=MyBot"
curl -X POST "http://localhost:1242/Api/BotManager/Disable?botName=MyBot"
curl "http://localhost:1242/Api/BotManager/IsEnabled/MyBot"
curl "http://localhost:1242/Api/BotManager/Status"
```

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

If the bot's master is the bot itself, or no master is configured, the plugin logs a warning and skips the trade. If `SendInventory` fails, the plugin logs the error and does not retry.

## Badge crafting

Send the `CRAFTBADGE` command (aliases: `CRAFTBADGES`, `CB`) to a bot to craft every badge it is able to craft:

```
CRAFTBADGE
```

Optionally pass a number to craft at most that many badges (e.g. `CRAFTBADGE 2` crafts up to 2 craftable badges; if the bot has fewer, all available are crafted):

```
CRAFTBADGE 2
```

Requires **Master** access. Each successfully crafted badge grants the bot's Steam profile 100 XP, and crafting enough badges can level the profile up. Note that crafting consumes the badge's card drops.

**Responses:**
- `<botName> Crafted X/Y badge(s) successfully.` — reported after the crafts complete (`Y` reflects the number attempted, which is the count given or the number of craftable badges).
- `<botName> No craftable badges found.` — the bot has nothing craftable.
- `<botName> Bot is not connected.` — the bot is not connected and logged on.
- `<botName> Failed to fetch craftable badges (network error).` — the badges page could not be fetched.
- `<botName> Invalid badge count.` — a count was given but it is not a positive number (e.g. `0`, `-1`, `abc`); no badges were crafted.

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

Requires **Master** access. The plugin checks first: when the SteamID is already a friend (or an invite is pending), no duplicate invite is sent. Replies follow the `<botName> OK` / `<botName> Error: <reason>` contract so automation can parse them.

**Responses:**
- `<botName> OK` — the invite was sent.
- `<botName> OK (already friends)` — already friends (or invite pending); nothing was sent.
- `<botName> Error: <reason>` — the invite could not be sent (including self-invite attempts).
- `<botName> Bot is not connected.` — the target bot is not connected and logged on.
- `<botName> Bot not found.` — the named bot does not exist.
- `<botName> Usage: ADDFRIEND <botName> <steamId>` — missing bot name or a missing/non-numeric SteamID; nothing was sent.

## Automatic updates

To allow ASF to auto-update this plugin, add it to your ASF global config (`globalConfig.json`):

```json
{
  "PluginsUpdateMode": 3,
  "PluginsUpdateList": {
    "ASFPlus": true
  }
}
```

When a new `vX.Y.Z.W` release is published, ASF downloads `ASFPlus.zip` from the latest release, replaces the binaries in `plugins/ASFPlus/`, and restarts.

> **Upgrading from BotManager.Plugin or CSInventory.Plugin?** Update the `PluginsUpdateList` key from the old plugin names to `ASFPlus`, and reinstall as `plugins/ASFPlus/`. The `/Api/BotManager` endpoints and `SendCSItems` config behave exactly as before.

## Building

Requires the .NET 10.0 SDK and Git.

```bash
git clone --recursive https://github.com/jcarloscandela/ASFPlus.git
cd ASFPlus
dotnet build -c Release
# or
build.bat
```

The compiled plugin is at `ASFPlus/bin/Release/net10.0/ASFPlus.dll`.

## Project layout

```
ASFPlus/
├── ASFPlus/                    # Plugin source
│   ├── ASFPlus.cs              # Entry point - ASF lifecycle + monitoring + updates
│   ├── CSBotConfig.cs          # SendCSItems config parser (pure)
│   ├── CSItemUtilities.cs      # CS item filtering, master-account evaluation
│   ├── CSItemForwarder.cs      # Startup scan + trade-offer forwarding
│   ├── BotManagementService.cs # Bot enable/disable/status logic
│   ├── BotManagerController.cs # REST API controller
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
