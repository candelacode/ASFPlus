## Why

`BotManager.Plugin` (REST endpoints to enable/disable/status bots) and `CSInventory.Plugin` (forwards CS items from bot inventories to the master account) are two separate ASF plugins that run on the same farm and touch the same bots. Maintaining them as separate repos duplicates the ASF plugin scaffolding, the GitHub auto-update logic, the release/build machinery, and the tests. We want one consolidated plugin, named **ASFPlus** (repo `candelacode/ASFPlus`), that carries both feature sets, using the cleaner, better-structured `CSInventory.Plugin` as the structural blueprint.

## What Changes

- **Consolidate** the two plugin source trees into a single `ASFPlusPlugin` project inside this `Candela.Plugin` repo.
- **Rename** the plugin to `ASFPlus`: exported plugin `Name`, GitHub `RepositoryName = "candelacode/ASFPlus"`, assembly name `ASFPlusPlugin`, release asset `ASFPlusPlugin.zip`.
- **Carry over** all CS inventory behavior unchanged: startup scan, trade-result monitoring, CS item filtering (appId 730 / contextID 2), forwarding to master, and the per-bot `SendCSItems` config flag (default `false`).
- **Carry over** all bot-management behavior: enable (extract config zip), disable (archive config), status listing, and is-enabled query.
- **Keep the existing bot REST API contract**: all four endpoints (`Enable`, `Disable`, `IsEnabled/{botName}`, `Status`) remain under the `/Api/BotManager` route so existing callers keep working.
- **Reuse** the single GitHub auto-update implementation (including the `v`/`V` tag-prefix and 4-part version parsing fix) with `RepositoryName` pointing at the new repo.
- **Restructure** into the CSInventory module layout: pure parsers/utilities that do not depend on `Bot`, and a thin entry point implementing only ASF interfaces.
- **Preserve** the xUnit test projects covering both the bot-management service/controller and the CS item logic/update parsing.
- **Replace** the per-repo build/release scaffolding with a single `.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `build.bat`, `architecture.md`, `README.md`, and `.github/workflows` (CI + release publishing the ASFPlusPlugin zip).

## Capabilities

### New Capabilities
- `asf-plugin-development`: ASF plugin contract used by ASFPlus (plugin interfaces, export, `.csproj` shape, shared dependency handling).
- `plugin-code-organization`: module boundaries and file layout of the consolidated plugin (pure helpers vs `Bot`-dependent logic).
- `bot-management`: REST API to enable, disable, list status, and query enabled-state of bots via config archive manipulation.
- `bot-startup-cs-scan`: one-time CS inventory scan when a bot logs on, forwarding found items to the master account.
- `cs-item-monitor`: detection of CS items received by bots after trade offers.
- `cs-inventory-config`: per-bot `SendCSItems` configuration flag that gates CS forwarding.
- `trade-notification`: forwarding of detected CS items to the bot's master account via trade offer.
- `github-autoupdate`: GitHub-based automatic plugin updates for ASFPlus.
- `github-tag-version-parsing`: robust parsing of `vX.Y.Z.W` release tags into `System.Version` for update checks.

### Modified Capabilities
<!-- None: the Candela.Plugin openspec has no existing specs; every capability above is new to this repo. -->

## Impact

- **Affected code**: new `ASFPlusPlugin/` source project; new `ASFPlusPlugin.Tests/`; new solution and repo scaffolding. The old `BotManager.Plugin` and `CSInventory.Plugin` repos are not edited.
- **Dependencies**: same as before (ArchiSteamFarm submodule, `System.Composition.AttributedModel`, `SteamKit2`, `Microsoft.AspNetCore.OpenApi`, `JetBrains.Annotations.Sources`).
- **APIs**: REST contract under `/Api/BotManager` is preserved **BREAKING** only in that callers must now install the new plugin package instead of the two old ones.
- **Config**: `SendCSItems` per-bot property remains the gate for CS forwarding (no new config keys required).
- **Release**: single release pipeline publishing `ASFPlusPlugin.zip`; auto-update opt-in list key changes from the two old plugin names to `ASFPlusPlugin`.
