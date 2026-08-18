# ASFPlus.Plugin

A plugin for [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm) that combines bot management with CS item inventory forwarding. It merges the former `BotManager.Plugin` and `CSInventory.Plugin` into a single ASF plugin, **ASFPlusPlugin**.

## Features

- **Bot management REST API**: enable, disable, list status, and query the enabled state of bots via ASF's IPC interface.
- **CS item detection** in bot inventories after trade offers.
- **Startup scan** of bot CS inventory when the bot logs on.
- **Per-bot opt-in** via the `SendCSItems` JSON property (default: `false`).
- **Explicit state logging** so you can confirm forwarding is on or off at a glance.
- **Automatic updates** via GitHub releases.

## Installation

1. Download the latest release from [Releases](https://github.com/candelacode/ASFPlus/releases)
2. Extract the contents to ASF's `plugins/ASFPlusPlugin/` directory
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

## Automatic updates

To allow ASF to auto-update this plugin, add it to your ASF global config (`globalConfig.json`):

```json
{
  "PluginsUpdateMode": 3,
  "PluginsUpdateList": {
    "ASFPlusPlugin": true
  }
}
```

When a new `vX.Y.Z.W` release is published, ASF downloads `ASFPlusPlugin.zip` from the latest release, replaces the binaries in `plugins/ASFPlusPlugin/`, and restarts.

> **Upgrading from BotManager.Plugin or CSInventory.Plugin?** Update the `PluginsUpdateList` key from the old plugin names to `ASFPlusPlugin`, and reinstall as `plugins/ASFPlusPlugin/`. The `/Api/BotManager` endpoints and `SendCSItems` config behave exactly as before.

## Building

Requires the .NET 10.0 SDK and Git.

```bash
git clone --recursive https://github.com/candelacode/ASFPlus.git
cd Candela.Plugin
dotnet build -c Release
# or
build.bat
```

The compiled plugin is at `ASFPlusPlugin/bin/Release/net10.0/ASFPlusPlugin.dll`.

## Project layout

```
Candela.Plugin/
├── ASFPlusPlugin/              # Plugin source
│   ├── ASFPlusPlugin.cs        # Entry point - ASF lifecycle + monitoring + updates
│   ├── CSBotConfig.cs          # SendCSItems config parser (pure)
│   ├── CSItemUtilities.cs      # CS item filtering, master-account evaluation
│   ├── CSItemForwarder.cs      # Startup scan + trade-offer forwarding
│   ├── BotManagementService.cs # Bot enable/disable/status logic
│   ├── BotManagerController.cs # REST API controller
│   └── ASFPlusPlugin.csproj
├── ASFPlusPlugin.Tests/        # xUnit unit tests
├── ArchiSteamFarm/             # ASF source (git submodule)
├── Directory.Build.props       # Version + signing settings
├── Directory.Packages.props
└── ASFPlusPlugin.slnx
```

For the per-file layout, plugin interface details, the release workflow, and contributor notes, see [architecture.md](architecture.md).

## Contributing

Contributions are welcome — please open a Pull Request.

## License

Apache License 2.0 — see [LICENSE.txt](LICENSE.txt).

## Acknowledgments

- [ArchiSteamFarm](https://github.com/JustArchiNET/ArchiSteamFarm)
- [ASF-PluginTemplate](https://github.com/JustArchiNET/ASF-PluginTemplate)
