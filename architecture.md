# Architecture

Technical reference for ASFPlus: per-file layout, the ASF plugin interfaces used, build/release mechanics, and contributor notes. The [README](README.md) is the operator-facing entry point.

## Project layout

```
ASFPlus/
├── ASFPlus/                    # Plugin source
│   ├── ASFPlus.cs              # Entry point - ASF lifecycle + CS monitoring + updates
│   ├── CSBotConfig.cs          # SendCSItems config parser (pure, no Bot dependency)
│   ├── CSItemUtilities.cs      # CS item filtering, master-account evaluation
│   ├── CSItemForwarder.cs      # Startup scan + trade-offer forwarding
│   ├── BotManagementService.cs # Bot enable/disable/status logic over the config directory
│   ├── BotManagerController.cs # REST API controller under /Api/BotManager
│   ├── FarmingStateTracker.cs # Per-bot lifecycle/farming transition timestamps observed by the plugin
│   ├── BotFarmingStatusService.cs # Structured farming-state derivation over live CardsFarmer + tracker records
│   ├── BotFarmingStatusApiModels.cs # Farming-status request/response DTOs
│   ├── BotConfigController.cs, BotConfigService.cs, BotConfigApiModels.cs, BotConfigRequestValidator.cs, AsfConfigDirectory.cs # /Api/BotConfig
│   ├── BadgeCraftingCommand.cs, BadgeCraftingWebRequest.cs, BadgeCraftingHtmlParser.cs # CRAFTBADGE command + scraping
│   ├── BadgeCraftingController.cs, BadgeCraftingEndpointService.cs, BadgeCraftingApiModels.cs # /Api/BadgeCrafting
│   ├── PrivacyCommand.cs       # SETINVPRIVACY / SETGAMEDETAILSPRIVACY entry, parsing, payload, formatting
│   ├── PrivacyWebRequest.cs    # Steam Community HTTP for reading/changing privacy settings
│   ├── PrivacyHtmlParser.cs    # Pure parser of the privacy settings page
│   ├── FriendInviteCommand.cs  # ADDFRIEND / FRIENDSTATUS entry, parsing, friend check/status, invite, formatting
│   └── ASFPlus.csproj
├── ASFPlus.Tests/              # xUnit unit tests
├── ArchiSteamFarm/             # ASF source (git submodule)
├── Directory.Build.props       # Version + signing settings
├── Directory.Packages.props
└── ASFPlus.slnx
```

### Module boundaries

- `ASFPlus` (entry point) — only ASF interface implementations and per-bot state. All CS item logic is delegated; bot-management logic lives in the service/controller.
- `CSBotConfig` — pure parser, no `Bot` dependency, no logging. Returns the parsed value, validity, and whether the user explicitly set the key.
- `CSItemUtilities` — pure helpers: `FilterCsItems`, `EvaluateMasterForForwarding`, the `CSAppID` / `CSContextID` constants.
- `CSItemForwarder` — depends on `Bot`; owns the `ForwardCsItemsToMaster` and `PerformStartupScan` methods.
- `BotManagementService` — no `Bot` dependency; manipulates bot config archives in ASF's config directory.
- `BotManagerController` — ASP.NET controller exposing the REST endpoints.
- `FarmingStateTracker` — static per-bot transition records (loaded, logged on/off, farming started/stopped/finished) fed by entry-point plugin events; retained after unload as last-observed-episode data.
- `BotFarmingStatusService` — read-only structured farming state: exact loaded-bot resolution plus live `CardsFarmer` reads merged with tracker records; pure state/state-since derivation lives in `FarmingStateResolver` for unit testing without `Bot` instances.
- `BotConfigService` — config template/create/status operations plus safe level-up inspection and preference updates; reads/writes only in ASF's active config directory.
- `BotConfigController` — typed authenticated IPC endpoints under `/Api/BotConfig`.
- `BotConfigApiModels` — request/response DTOs shared by the plugin API contract.
- `BotConfigRequestValidator` — rejects invalid bot names and path-like input before file access.
- `AsfConfigDirectory` — resolves the active ASF `config` directory and is shared by config and bot-management services.
- `BadgeCraftingCommand` - command entry and shared craft core; checks the bot is connected, fetches craftable badge variants, repeats crafts per variant up to its remaining level capacity (normal `5 - level`, foil once) and the optional count (or all available when none given), continues past per-variant rejections (single attempt each), honors cancellation, logs one summary (crafted/attempted/rejected), and formats the confirmed/attempted command result.
- `BadgeCraftingWebRequest` - Steam Community HTTP: fetches the craftable-badges page (`UrlGetToHtmlDocumentWithSession`) with the resolved profile link and crafts a badge via the `ajaxcraftbadge` POST (`UrlPostToJsonObjectWithSession`) using `ReturnClientErrors | ReturnServerErrors | AllowInvalidBodyOnErrors` and `maxTries: 1`; classifies confirmed, rejected, and transport-error outcomes, with confirmed requiring the response `success` EResult (legacy `result` fallback) to be `OK`.
- `BadgeCraftingHtmlParser` - pure parser of the badges page into `Dictionary<(int AppId, bool Foil), int>` keyed by appId+foil with the current positive level.
- `BadgeCraftingController` - authenticated ASF IPC controller at `/Api/BadgeCrafting` (`POST Craft`); validates requests and maps service failures to `400`/`404`/`409`/`503`.
- `BadgeCraftingEndpointService` - resolves the exact loaded bot (no wildcard expansion), invokes the shared craft core, and maps outcomes to `BadgeCraftingResult` or `BadgeCraftingApiException` error codes.
- `BadgeCraftingApiModels` - request/response DTOs (`CraftBadgesRequest`, `BadgeCraftingResult`) for the badge-crafting API.
- `PrivacyCommand` — command entry for `SETINVPRIVACY`/`INVPRIVACY` and `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY`; parses the target bot + value, applies the requested value to the privacy payload (auto-raising Profile when a child setting would be more public), and formats all responses. Also hosts the `PrivacySettings` DTO (six `Privacy*` properties + `CommentPermission`) and the `PrivacySetting` enum.
- `PrivacyWebRequest` — Steam Community HTTP: GETs `<profile>/edit/settings` (`UrlGetToHtmlDocumentWithSession`) to read current values and POSTs `<profile>/ajaxsetprivacy` (`UrlPostToJsonObjectWithSession`) with `eCommentPermission` + a `Privacy` JSON of the six settings, returning success when the response `EResult` is `OK`.
- `PrivacyHtmlParser` — pure parser of the privacy settings page into `PrivacySettings`; returns `null` when any required field is missing or unparseable (fail-closed, so a layout change can never cause an unintended overwrite).

## How it works (technical)

The plugin implements several ASF plugin interfaces and consults the per-bot `SendCSItems` config on each event:

### Command surface — `OnBotCommand`

The plugin implements `IBotCommand2` so it can respond to commands sent to a bot via Steam chat or IPC. `OnBotCommand` forwards its cancellation token to command handlers. It dispatches the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command (at Master access) to `BadgeCraftingCommand.ResponseCraftBadge`, first parsing an optional count argument (`args[1]`) with `TryParseBadgeCraftCount` — a non-positive or non-numeric count yields an "Invalid badge count." response without crafting; it then dispatches the `ADDFRIEND` command (case-insensitive verb, Master access) to `FriendInviteCommand.ResponseAddFriend`, which parses `<botName> <steamId>` with `TryParseAddFriendArgs` - a missing bot name or a missing/non-numeric/zero SteamID yields a usage response without sending anything; it also dispatches `FRIENDSTATUS` (case-insensitive verb, Master access) to `FriendInviteCommand.ResponseFriendStatus`, which shares the same parser and resolution; it then dispatches the privacy commands via `IsSetInventoryPrivacyCommand`/`IsSetGameDetailsPrivacyCommand` (case-insensitive verbs, Master access) to `PrivacyCommand.ResponseSetInventoryPrivacy`/`ResponseSetGameDetailsPrivacy`; unrecognized commands return `null` so ASF or other plugins can handle them.

### Startup scan — `OnBotLoggedOn`

Triggered when a bot becomes connected and logged on. If `SendCSItems` is `true`, the plugin calls `bot.Actions.GetInventory(appID: 730, contextID: 2)`, filters the result through `CSItemUtilities.FilterCsItems`, and forwards any found items via `CSItemForwarder.ForwardCsItemsToMaster`. The scan is guarded by a per-bot `ConcurrentDictionary` so reconnects do not re-trigger it.

### Trade-result forwarding — `OnBotTradeOfferResults`

Triggered after a bot processes a trade offer. The plugin walks `tradeResults[].ItemsToReceive`, filters CS items through `CSItemUtilities.FilterCsItems`, and forwards them via `CSItemForwarder.ForwardCsItemsToMaster`.

### SendCSItems config

- `CSBotConfig.TryGetSendCsItems(properties, out enabled, out explicitlySet)` returns:
  - `enabled = true` only when the user explicitly set `"SendCSItems": true`.
  - `explicitlySet = true` whenever the key is present in the JSON (valid or not).
  - The default is `false` for all "no value" cases (null dictionary, missing key, non-boolean value).
- The entry point calls `IsSendCsItemsEnabled(bot)` on every event, which:
  1. Emits the invalid-value warning if the parser returned `valid == false`.
  2. Emits `SendCSItems is enabled.` / `SendCSItems is disabled.` info line if `explicitlySet == true`.
  3. Stays silent if `explicitlySet == false`.
  4. Returns the `enabled` flag, which the caller uses to gate forwarding.

### Bot management — `BotManagementService`

The shared `AsfConfigDirectory` resolver resolves ASF's active config directory from its process working directory and ASF's `config` directory. `BotManagementService` derives bot state purely from files there; config operations use the same resolver.

- **Enabled bots**: have `.json` (and optionally `.db`) config files.
- **Disabled bots**: have `.zip` archive files.
- **Enable**: extracts the bot's zip back into the config directory and deletes the archive.
- **Disable**: creates a zip of the bot's config files and removes the originals.
- System files (`.gitkeep`, `ASF.json`, `ASF.db`, etc.) are filtered out of bot management.

The controller (`/Api/BotManager/Enable`, `/Disable`, `/IsEnabled/{botName}`, `/Status`) delegates to the service and maps results to ASF `GenericResponse`/`GenericResponse<T>` shapes.

### Farming status — `POST /Api/BotManager/FarmingStatus`

The entry point implements `IBotCardsFarmerInfo` in addition to its existing interfaces and records every lifecycle/farming transition into `FarmingStateTracker` (init → loaded, logged on/off, farming started/stopped/finished with the finish's farmed-something flag), following the `BotStartupScanned` per-bot state precedent. The endpoint accepts `{ botNames: [...] }` (missing/empty/invalid → `400`, mirroring `ValidateFarmingStatusRequest`) and returns one `BotFarmingStateResponse` per requested bot: names with no loaded bot report `NotLoaded` inside the batch instead of failing it. For loaded bots the state derives live — `NotConnected` when not connected/logged on, then `Paused`, `Farming` (`CardsFarmer.NowFarming`), else `Idle` — with queue sizes, remaining cards, and current games copied from `GamesToFarmReadOnly`/`CurrentGamesFarmingReadOnly`. `stateSinceUtc` is the last recorded transition relevant to the derived state (nullable when nothing was observed; never fabricated) and `lastFinishedFarmedSomething == false` with an empty queue is the authoritative nothing-to-farm signal. The query is read-only and inherits the global `/Api` authentication via `ArchiController`, like every sibling controller.

### Bot config API — `/Api/BotConfig`

The dedicated `BotConfigController` delegates to `BotConfigService`; all routes remain under ASF's global `/Api` authentication middleware. When `IPCPassword` is configured, clients send it in the `Authentication` header. The plugin does not log request bodies, template payloads, or credentials.

| Route | Request | Successful result |
|---|---|---|
| `GET /Api/BotConfig/Templates` | none | `GenericResponse` with `result: [{ botName, json }]`; `ASF.json` is excluded and names are sorted case-insensitively |
| `POST /Api/BotConfig/Create` | `{ botName, templateBotName, steamPassword }` | `result: { changed, message, json }`; `json` retains the existing SteamTools create-config response and contains the new password |
| `POST /Api/BotConfig/Status` | `{ botNames: [...] }` | `result: { statuses: { botName: "Configured|Zipped|NotConfigured" } }`; no filesystem path is returned |
| `POST /Api/BotConfig/LevelUp/Inspect` | `{ botName }` | `result: { exists, isValidJson, hasSendCSItems, sendCSItems, errorCode, message }`; no complete config JSON is returned |
| `PUT /Api/BotConfig/LevelUp/Preferences` | `{ botName, farmingPreferences, tradingPreferences, sendCSItems, lootableTypes }` | `result: { changed, message }`; unrelated config properties are preserved |

A null `tradingPreferences` removes that property; null `sendCSItems` or `lootableTypes` preserves the current value. Repeated updates that already match succeed without a write. Validation/conflict/storage failures map to `400`/`409`/`503`; missing or invalid level-up configs map to `422`.

### Badge crafting - `CRAFTBADGE` / `CB`

`BadgeCraftingCommand.ResponseCraftBadge(bot, count, cancellationToken)` runs on the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command (Master access, optional `count` argument) and shares `ExecuteCraftRunAsync` with the badge-crafting endpoint:

1. Returns "Bot is not connected." if the bot is not connected and logged on.
2. Fetches the craftable badge variants via `BadgeCraftingWebRequest.FetchCraftableBadgesAsync`, which resolves the profile link once, GETs `<profile>/badges/` with `UrlGetToHtmlDocumentWithSession` and the cancellation token, and parses the page with `BadgeCraftingHtmlParser`. A null fetch yields a network-error response.
3. Returns "No craftable badges found." if the map is empty (the command returns `Error:`; the API returns `200` with zero counts).
4. Crafts via `CraftAvailableBadgesAsync` using a round-robin sweep over distinct `(appId, foil)` targets with capacity `max(0, 5 - level)` for normal badges and `1` for foil badges, until the requested confirmed count is reached or no targets remain. Each attempt calls `BadgeCraftingWebRequest.CraftBadge` with the resolved profile link and cancellation token, POSTing `appid`, `series=1`, `border_color` (foil flag), `levels=1` to `<profile>/ajaxcraftbadge/` with `ReturnClientErrors | ReturnServerErrors | AllowInvalidBodyOnErrors` and `maxTries: 1`; the response `success` EResult (legacy `result` fallback) must be `OK`. A rejected or transport-failed attempt removes that target for this invocation and the sweep continues with the others, with a short delay between attempts. When no count is given, sweeps repeat until Steam rejects further crafts for each target. Each confirmed craft grants the profile 100 XP.
5. Logs one info summary with crafted, attempted, and rejected counts. Expected 4xx/5xx rejections are handled in a single request without ASF retry/log-noise; only ASF's internal debug status line may remain per rejected HTTP response.
6. Reports `<botName> Crafted X/Y badge(s) successfully.` where `X` is the confirmed Steam craft count and `Y` is the number of craft attempts (including rejected attempts).

The badges page is parsed with `AngleSharp` (declared `IncludeAssets="compile"` so it is not bundled). The `BadgeCraftingHtmlParser` extracts appid from the craft button's `gamecards/<appid>` href and the current level from the badge description, keying targets by appId+foil (href ends in `border=1`) so normal and foil variants of one game remain distinct.

### Badge crafting API - `/Api/BadgeCrafting`

`BadgeCraftingController` (inheriting `ArchiController`, so all routes pass through ASF's `/Api` IPC authentication) exposes `POST /Api/BadgeCrafting/Craft`:

| Route | Request | Successful result |
|---|---|---|
| `POST /Api/BadgeCrafting/Craft` | `{ botName, count? }` | `GenericResponse<BadgeCraftingResult>` with `crafted`, `attempted`, `rejected`, `message` |

`BotConfigRequestValidator.ValidateCraftBadgesRequest` rejects a missing request, invalid bot name (400), or non-positive count (400). `BadgeCraftingEndpointService` resolves the exact loaded bot name via `Bot.GetBot` and rejects names that are not the bot's own name (no wildcard expansion/SteamID alias), returning `404` for unknown/unloaded bots, `409` for disconnected bots, and `503` when fetching the badges page fails. Completed runs (including partial/no-craftable results) return `200` with structured counts; the request cancellation token flows to the shared craft core and Steam HTTP calls, stopping remaining attempts.

### Profile privacy — `SETINVPRIVACY` / `SETGAMEDETAILSPRIVACY`

ASF's own `ArchiWebHandler.ChangePrivacySettings` / `UserPrivacy` are `internal`, so the plugin mirrors the HTTP flow using public `ArchiWebHandler` helpers already used for badge crafting. `ResponseSetPrivacyForBot` runs per targeted bot on the `SETINVPRIVACY`/`INVPRIVACY` and `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY` commands (Master access, `<botName> <public|private>` arguments):

1. Returns "Bot is not connected." if the bot is not connected and logged on.
2. Reads the current settings via `PrivacyWebRequest.FetchCurrentSettings`, which GETs `<profile>/edit/settings` with `UrlGetToHtmlDocumentWithSession` and parses Steam's `#profile_edit_config[data-profile-edit]` JSON (`Privacy.PrivacySettings` plus `Privacy.eCommentPermission`). Older pages using six `select[name="Privacy*"]` controls and `select[name="eCommentPermission"]` or checked radio inputs remain supported. A missing response, missing config, invalid field, or null parse yields a "Failed to read current privacy settings." response — **no POST is issued**, so nothing is changed on a read failure; the reason is logged without response contents or session data.
3. Builds the patch from the read values, then `PrivacyCommand.ApplyRequestedValue` sets only the targeted setting (`Inventory` or `OwnedGames`). Because Steam requires a child setting to be no more public than its parent, it also raises `Profile` to the requested value when the requested value is more public than the current Profile (requesting `private` never changes Profile). All other settings — Playtime, Friends List, Inventory Gifts, and comment permission — are preserved verbatim.
4. Sends the change via `PrivacyWebRequest.ChangePrivacySettings`, POSTing `eCommentPermission` and a `Privacy` JSON (`JsonSerializer.Serialize` of the six settings) to `<profile>/ajaxsetprivacy` with `UrlPostToJsonObjectWithSession`, and reports success when the response `EResult` is `OK`. The response DTO is ASF's public `ResultResponse` (`success` property).

Target resolution uses `Bot.GetBots(args[1])`, so ASF's usual bot-name syntax (names, `@ALL`, `@FARMING`, etc.) works and multiple bots are handled in parallel via `Utilities.InParallel`. The `ECommunityPrivacy` ordering (`Private(1) < FriendsOnly(2) < Public(3)`) is what makes the "more public" comparison a simple `<` check.

### Friend invite — `ADDFRIEND`

`FriendInviteCommand.ResponseAddFriend(bot, args)` runs on the `ADDFRIEND` command (Master access, `<botName> <steamId>` arguments), following the `PrivacyCommand` fan-out pattern (`Bot.GetBots`, `Utilities.InParallel`, `<botName>`-prefixed replies):

1. Returns a usage response when argument parsing fails (missing bot name, or a missing/non-numeric/zero SteamID) - nothing is sent.
2. Returns `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` using the requested bot name when `Bot.GetBots` resolves no bots (for example, disabled/zipped targets not loaded by ASF). `FormatBotNotFound` stays untouched for the craft command's receiver-prefixed contract.
3. Per targeted bot, returns `<targetBot> Error: Bot is not connected.` when it is not connected and logged on, and an `Error:` reply when the SteamID equals the bot's own.
4. Checks `SteamFriends.GetFriendRelationship(steamId)` first (the read-then-invite seam taken from ASFEnhance's friend commands): `Friend` or `RequestInitiator` short-circuits to `<botName> OK (already friends)` with no duplicate invite.
5. Otherwise sends exactly one invite via `SteamFriends.AddFriend(steamId)` - success replies `<botName> OK`, a thrown error replies `<botName> Error: <reason>` (never a false `OK`). `AddFriend` is fire-and-forget at Steam protocol level, so success means the send did not throw; acceptance by the other account is out of scope.

Only the `ADDFRIEND` verb is registered (no `AF` alias) to avoid double replies when ASFEnhance - which registers `ADDFRIEND`/`AF` - is loaded alongside this plugin.

### Friend status - `FRIENDSTATUS`

`FriendInviteCommand.ResponseFriendStatus(bot, args)` runs on the `FRIENDSTATUS` command (Master access, `<botName> <steamId>` arguments), sharing `TryParseAddFriendArgs` and the `ADDFRIEND` fan-out pattern:

1. Returns `<receiverBot> Usage: FRIENDSTATUS <botName> <steamId>` when argument parsing fails - no relationship is reported.
2. Returns `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` when `Bot.GetBots` resolves no bots.
3. Per targeted bot: `<targetBot> Error: Bot is not connected.` when it is not connected and logged on; otherwise `GetFriendStatusReply` calls `SteamFriends.GetFriendRelationship(steamId)` through a read-only delegate and `FormatFriendRelationship` maps the result to a stable token: `Friend`, `RequestInitiator`, `RequestRecipient`, `None`, `Blocked`, `Ignored`, `Suggested` (SteamKit2's `IgnoredFriend` value 6), or `Unknown` for any other/undefined value. Unexpected exceptions are logged as warnings and returned as `<targetBot> Error: <reason>`. The command never calls `AddFriend` or `RemoveFriend`.

Public Inventory and Game Details operations log one info-level outcome per target through `targetBot.ArchiLogger`, including success, unavailable-target, read-failure, and change-failure results. Private operations preserve the existing behavior and do not use the public-outcome log path.

## Plugin development (ASF primer)

This section summarizes the ASF plugin contract. For the full guide, see the [ASF Plugins development wiki](https://github.com/JustArchiNET/ArchiSteamFarm/wiki/Plugins-development).

### .csproj shape

A plugin is a standard .NET library targeting the same framework as ASF (here, `net10.0`). The `.csproj` references the ASF assembly and `System.Composition.AttributedModel` with `IncludeAssets="compile"` so they are not bundled into the plugin output:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="System.Composition.AttributedModel" IncludeAssets="compile" />
    <PackageReference Include="SteamKit2" IncludeAssets="compile" />
    <PackageReference Include="AngleSharp" IncludeAssets="compile" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\ArchiSteamFarm\ArchiSteamFarm\ArchiSteamFarm.csproj" ExcludeAssets="all" Private="false" />
  </ItemGroup>
</Project>
```

### IPlugin and export

A plugin class must inherit from `IPlugin` (or a more specialized interface) and be annotated with `[Export(typeof(IPlugin))]` so ASF can discover and load it via `System.Composition`:

```csharp
using System.Composition;
using System.Threading.Tasks;
using ArchiSteamFarm;
using ArchiSteamFarm.Plugins;

namespace MyPlugin;

[Export(typeof(IPlugin))]
public sealed class MyPlugin : IPlugin {
    public string Name => nameof(MyPlugin);
    public Version Version => typeof(MyPlugin).Assembly.GetName().Version ?? throw new InvalidOperationException(nameof(Version));

    public Task OnLoaded() {
        ASF.ArchiLogger.LogGenericInfo("Hello World!");
        return Task.CompletedTask;
    }
}
```

### Common plugin interfaces

| Interface | Purpose |
|---|---|
| `IASF` | ASF initialization (`OnASFInit`) |
| `IBot` | Bot lifecycle (`OnBotInit`, `OnBotDestroy`) |
| `IBotModules` | Per-bot config properties (`OnBotInitModules`) |
| `IBotConnection` | Bot connection events (`OnBotLoggedOn`, `OnBotDisconnected`) |
| `IBotTradeOfferResults` | Trade offer processing results (`OnBotTradeOfferResults`) |
| `IBotSteamClient` | Custom SteamKit2 handlers |
| `IBotCommand2` | Custom commands |
| `IGitHubPluginUpdates` | GitHub-based automatic plugin updates |
| `IPluginUpdates` | Custom update mechanism |

See [`ArchiSteamFarm.Plugins.Interfaces`](https://github.com/JustArchiNET/ArchiSteamFarm/tree/main/ArchiSteamFarm/Plugins) and the [ExamplePlugin](https://github.com/JustArchiNET/ArchiSteamFarm/tree/main/ArchiSteamFarm/Plugins/ExamplePlugin) for full examples.

### Shared dependency handling

Dependencies already included in ASF (`ArchiSteamFarm`, `SteamKit2`, `AngleSharp`, etc.) should be marked with `IncludeAssets="compile"` to avoid bundling them in the plugin output. Only include libraries that ASF does not ship (e.g. `Discord.Net`).

### Native dependencies caveat

ASF OS-specific builds trim the .NET runtime to reduce size. Plugins that use .NET features not covered by the trimmed runtime may encounter `System.MissingMethodException` or `System.Reflection.ReflectionTypeLoadException`. Verify against the ASF **generic** build first; running custom plugins in the generic ASF flavor is recommended.

## Automatic updates (interface side)

The plugin implements `IGitHubPluginUpdates` with `RepositoryName = "candelacode/ASFPlus"`. ASF picks it up when the user opts in via `PluginsUpdateMode` / `PluginsUpdateList` (see [README — Automatic updates](README.md#automatic-updates)).

ASF supports two update interfaces in general:

- **`IGitHubPluginUpdates`**: GitHub-based. Set `RepositoryName`, use version-parsable tags, ensure the plugin's `Version` matches the tag, and attach a `.zip` release asset with the plugin DLL at the root.
- **`IPluginUpdates`**: Custom. Override `GetTargetReleaseURL()`. Supports `OnPluginUpdateProceeding()` and `OnPluginUpdateFinished()` hooks.

The plugin overrides `IPluginUpdates.GetTargetReleaseURL` because the default `IGitHubPluginUpdates` implementation in the bundled ASF build does not strip a leading `v`/`V` from release tags before constructing a `System.Version`, which would throw `FormatException`. The override delegates to the same `GitHubService.GetLatestRelease` API and uses the internal `ParseTagAsVersion` helper.

## Releasing (maintainer-side)

To cut a new release:

1. Bump `<Version>` in `Directory.Build.props` to the new 4-part value (e.g. `1.0.1.0`). The version MUST be 4 parts (`Major.Minor.Build.Revision`) and parsable as a `System.Version`. The 3-part form `1.0.1` is not accepted.
2. Commit on `main`:
   ```bash
   git add Directory.Build.props
   git commit -m "Bump version to 1.0.1.0"
   git push origin main
   ```
3. Tag and push:
   ```bash
   git tag v1.0.1.0
   git push origin v1.0.1.0
   ```
4. The `.github/workflows/publish.yml` `release` job runs automatically. It builds the plugin on `ubuntu-latest`, `macos-latest`, and `windows-latest`, generates `SHA512SUMS`, and publishes a non-prerelease GitHub release with `ASFPlus.zip` (plus per-OS zips) attached.

The tag body (the part after `v`) MUST match `<Version>` exactly. If they differ, the build still succeeds but the DLL's version will not match the tag and ASF will not auto-update users.

## Contributing

- Specs live in [`openspec/specs/`](openspec/specs/) and are the source of truth for behavior. Active change proposals live in [`openspec/changes/`](openspec/changes/); archived changes are under `openspec/changes/archive/`.
- To propose a behavior change, create a new change directory using the OpenSpec CLI and fill in `proposal.md`, `design.md`, `tasks.md`, and any `specs/<capability>/spec.md` deltas. The CI / reviewers expect spec-level coverage for any behavior change.
- Keep modules pure where possible: parsers and utilities should not depend on `Bot` or perform logging. Logging stays in the entry point.
