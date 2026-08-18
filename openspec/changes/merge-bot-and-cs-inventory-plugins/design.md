## Context

Two existing ASF plugins (`BotManager.Plugin` and `CSInventory.Plugin`) are to be consolidated into a single plugin in this repo, named **ASFPlus** (repo `candelacode/ASFPlus`). `CSInventory.Plugin` is the structural blueprint because its module boundaries are cleaner: a thin entry point implementing only ASF interfaces, pure static parsers/utilities, and a small `Bot`-dependent forwarder. See `proposal.md` for the motivation and scope. The Candela.Plugin `openspec` is currently empty, so every capability is net-new to this repo.

## Goals / Non-Goals

**Goals:**
- Produce a single `ASFPlusPlugin` class implementing all ASF interfaces needed by both feature sets (bot lifecycle, bot modules, connection, trade results, GitHub updates, IPC controller registration).
- Preserve every externally observable behavior: the four `/Api/BotManager` REST endpoints and the full CS forwarding behavior gated by `SendCSItems`.
- Reuse the existing, proven code as-is where possible, renamed to the `ASFPlus`/`ASFPlusPlugin` identifiers and namespace.
- Keep a single set of repo scaffolding (`.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `build.bat`, `.github/workflows`, `architecture.md`, `README.md`) and one test project.

**Non-Goals:**
- Not changing the REST route or JSON response shapes (callers keep working).
- Not introducing new config keys; `SendCSItems` remains the only per-bot flag.
- Not writing brand-new implementations — the merge ports existing, tested logic.
- Not modifying the upstream `BotManager.Plugin` or `CSInventory.Plugin` repos.

## Decisions

**1. Single plugin class `ASFPlusPlugin` (namespace `ASFPlus.Plugin`).**
The merged entry point implements `IASF`, `IBot`, `IBotConnection`, `IGitHubPluginUpdates`, `IBotModules`, and `IBotTradeOfferResults` in one class, exporting it with `[Export(typeof(IPlugin))]`. The bot-management REST controller is a separate ASP.NET controller class auto-discovered by ASF's IPC, so it lives alongside the entry point.
- Rationale: ASF loads one plugin instance; consolidating the interfaces into one class keeps lifecycle/signals in one place.
- Alternative considered: two plugin classes in one repo (one per feature) — rejected because the user wants a single merged plugin and a single auto-update target.

**2. Module layout mirrors CSInventory (from `plugin-code-organization` spec).**
- `ASFPlusPlugin.cs` — entry point: only ASF interface implementations and per-bot state (`BotAdditionalProperties`, `BotStartupScanned`).
- `CSBotConfig.cs` — pure parser for `SendCSItems` (no `Bot`, no logging).
- `CSItemUtilities.cs` — pure helpers: `CSAppID`/`CSContextID`, `FilterCsItems`, `EvaluateMasterForForwarding`.
- `CSItemForwarder.cs` — `Bot`-dependent forwarding + startup scan.
- `BotManagementService.cs` — pure(ish) bot enable/disable/status logic over the config directory (no `Bot`, no IPC).
- `BotManagerController.cs` — ASP.NET controller exposing the REST endpoints under `/Api/BotManager`.
- Rationale: keeps the entry point thin and makes each concern unit-testable without a live ASF runtime.

**3. Config directory resolution for bot management.**
`BotManagementService` computes the config directory as `Path.Combine(Directory.GetCurrentDirectory(), "config")` — matching the existing BotManager behavior (ASF runs with its config dir as CWD). No new config is required.
- Rationale: preserves current behavior with zero config burden.
- Alternative considered: reading ASF's `ASF.ArchiLogger`/config paths — rejected as unnecessary; the existing CWD-based approach is what shipped and works.

**4. GitHub auto-update with `v`/`V`-prefix handling.**
Port `CSInventoryPlugin`'s overridden `GetTargetReleaseURL` and `ParseTagAsVersion` verbatim (see `github-autoupdate` and `github-tag-version-parsing` specs), with `RepositoryName = "candelacode/ASFPlus"`. The asset/assembly name is `ASFPlusPlugin` (so `ASFPlusPlugin.zip` contains `ASFPlusPlugin.dll`).
- Rationale: the default `IGitHubPluginUpdates` DIM throws `FormatException` on `v`-prefixed tags; the override is required and already battle-tested in CSInventory.
- Alternative considered: dropping the override — rejected; it would break auto-update on the existing `vX.Y.Z.W` tags.

**5. Tests: one consolidated `ASFPlusPlugin.Tests` xUnit project.**
Port the existing tests:
- `BotManagementServiceTests` / `BotControllerTests` (from BotManager) for the bot management logic and controller responses.
- `CSInventoryPluginTests` / `CSInventoryPluginUpdateTests` (from CSInventory) for `SendCSItems` parsing, CS item filtering, master evaluation, and tag-version parsing.
- Add `InternalsVisibleTo("ASFPlusPlugin.Tests")` in the plugin `.csproj` so internal helpers are testable.
- Rationale: preserves the test coverage that made both plugins reliable.

**6. Release pipeline.**
Port `CSInventory.Plugin`'s `.github/workflows` (`ci.yml`, `publish.yml`, `bump-asf-reference.yml`) and Renovate config, changing project/asset names to `ASFPlusPlugin` and repo to `candelacode/ASFPlus`. `Directory.Build.props` keeps the 4-part `<Version>` convention.

## Risks / Trade-offs

- **Config directory coupling (CWD)** → Mitigation: keep existing behavior; the service still works in ASF's default layout. A future change could read the path from ASF directly, but that's out of scope.
- **Name change is BREAKING for auto-update** → Mitigation: documented in proposal; users must switch the `PluginsUpdateList` key from the two old names to `ASFPlusPlugin`. Behavior (REST + CS) is otherwise unchanged.
- **Two plugins' logic in one assembly** → Mitigation: module boundaries keep the entry point thin; separate test classes keep coverage isolated.
- **Submodule `ArchiSteamFarm` must be cloned with `--recursive`** → Mitigation: keep the submodule and `.gitmodules` as in the existing repos; README documents `git clone --recursive`.
- **Porting code introduces subtle regressions** → Mitigation: port logic verbatim (no refactors beyond renames); rely on the consolidated test project to catch regressions.

## Migration Plan

1. Scaffold the new repo layout (solution, props, submodule) in `Candela.Plugin`.
2. Port CS inventory modules and entry point, renamed to `ASFPlus`.
3. Port bot-management service and controller, renamed to `ASFPlus` and wired into the same entry point.
4. Port and adapt tests; build and run them.
5. Port release/CI workflows and docs; verify `dotnet build -c Release` and the post-build copy into the ASF plugins directory.
6. Rollback: prior releases remain available from the two existing repos; nothing in this change affects the old repos.

## Open Questions

None — naming, routes, and scope were confirmed up front (see proposal and the clarifying answers).
