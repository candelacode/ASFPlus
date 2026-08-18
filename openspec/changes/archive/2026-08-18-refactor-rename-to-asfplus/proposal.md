## Why

The merged plugin was scaffolded using the `ASFPlusPlugin` naming inherited from its two sources (CSInventory.Plugin and BotManager.Plugin), which leaves project, assembly, namespace, and documentation names inconsistent with the repository name `ASFPlus`. The project also references a `Candela.Plugin/` and `Properties/` layout in its docs that do not exist in the actual tree, and the recently added code has drifted from the specs. This change aligns every artifact with the canonical `ASFPlus` identity, keeps the ASF submodule out of the commit, and re-syncs the specs with the current code.

## What Changes

- **Rename the plugin identity** from `ASFPlusPlugin` to `ASFPlus` across the solution, project folders, assembly, plugin `Name` (which changes the `PluginsUpdateList` config key from `ASFPlusPlugin` to `ASFPlus`), and all `using`/namespace declarations. **BREAKING** for existing ASF installs: the `PluginsUpdateList` key and release artifact names change.
- **Unify namespaces** to `ASFPlus` for source and `ASFPlus.Tests` for tests (was `ASFPlus.Plugin` / `ASFPlusPlugin.Tests`).
- **Rename solution and project files** to `ASFPlus.slnx`, `ASFPlus/`, `ASFPlus.Tests/`, and update `Directory.Build.props` (`PluginName`, `PackageProjectUrl`), `build.bat`, and `.github/workflows/`.
- **Update `README.md` and `architecture.md`** to match the actual tree (remove stale `Candela.Plugin/` and `Properties/` references, use `ASFPlus` naming, correct the project layout and release mechanics).
- **Verify and expand unit tests** so they build and pass under the new names and namespaces; add coverage for any newly surfaced behavior.
- **Keep the `ArchiSteamFarm` submodule uncommitted** (already a gitmodule; confirm `.gitmodules` and ignore rules prevent its files being staged/committed).
- **Re-align specs with the current code**: update delta specs where behavior changed (plugin identity/artifact naming), and remove any stale requirements. Add unit-test coverage requirements where the code already behaves but is untested.

## Capabilities

### New Capabilities
- *(none — no new behavior domains are introduced; this is a rename + spec re-sync)*

### Modified Capabilities
- `github-autoupdate`: plugin identity and release artifacts are renamed from `ASFPlusPlugin` to `ASFPlus` — the `RepositoryName` stays `candelacode/ASFPlus`, but the release zip asset becomes `ASFPlus.zip` and the DLL `ASFPlus.dll`; the `Version` requirement's assembly type reference updates to `ASFPlus`.
- `plugin-code-organization`: the plugin's main class is renamed from `ASFPlusPlugin` to `ASFPlus` and the source namespace is `ASFPlus`; internal module references and scenarios are updated to match.

## Impact

- **Affected code**: every source and test `.cs` file (namespaces, `using`s, class name of the entry point), `ASFPlusPlugin.csproj`/`ASFPlusPlugin.Tests.csproj` (renamed to `ASFPlus.csproj`/`ASFPlus.Tests.csproj`), `ASFPlusPlugin.slnx`, `Directory.Build.props`, `build.bat`, `.github/workflows/ci.yml` and `publish.yml`.
- **APIs/behavior**: plugin public `Name` (`"ASFPlusPlugin"` → `"ASFPlus"`), `PluginsUpdateList` config key, and GitHub release asset/DLL names. `RepositoryName` (`candelacode/ASFPlus`) is unchanged.
- **Dependencies**: no new packages; the `ArchiSteamFarm` git submodule must not be committed.
- **Docs/specs**: `README.md`, `architecture.md`, and the `github-autoupdate` and `plugin-code-organization` main specs.
