## Context

See proposal.md - Why. The merged plugin was scaffolded with `ASFPlusPlugin` naming from its two sources; the target identity is `ASFPlus` following the ASFEnhance convention (folder/assembly/namespace/plugin `Name` all match the repo name). Current tree: `ASFPlusPlugin.slnx`, projects `ASFPlusPlugin/` and `ASFPlusPlugin.Tests/`, source namespace `ASFPlus.Plugin`, test namespace `ASFPlusPlugin.Tests`, plugin `Name => "ASFPlusPlugin"`, `RepositoryName => "candelacode/ASFPlus"`. The `ArchiSteamFarm` folder is a git submodule and must not be committed. Specs for `github-autoupdate` and `plugin-code-organization` reference the old names.

## Goals / Non-Goals

**Goals:**
- Consistent `ASFPlus` naming across solution, project folders, assembly, plugin `Name`, and namespaces.
- Docs (`README.md`, `architecture.md`) reflect the real tree (remove stale `Candela.Plugin/` and `Properties/` references).
- Specs for `github-autoupdate` and `plugin-code-organization` match the renamed identity.
- Unit tests build/pass under the new names and cover the plugin's behavior.
- `ArchiSteamFarm` submodule never staged or committed.

**Non-Goals:**
- No behavioral changes to bot-management or CS item forwarding logic.
- No new external dependencies.
- No restructuring of source files beyond the rename (module layout and responsibilities stay as specced).

## Decisions

- **Rename to `ASFPlus` everywhere.** Matches ASFEnhance's convention and the repo name. `git mv` preserves history for tracked files; new names: `ASFPlus.slnx`, `ASFPlus/`, `ASFPlus.Tests/`, `ASFPlus.csproj`, `ASFPlus.Tests.csproj`, `ASFPlus.cs` (entry point). Alternative considered: keep assembly `ASFPlusPlugin` and only fix namespaces — rejected because it leaves the plugin identity inconsistent with the repo.
- **Namespaces:** source `ASFPlus`, tests `ASFPlus.Tests`. Update all `using` directives and the `InternalsVisibleTo` value in the source csproj to `ASFPlus.Tests`.
- **Plugin `Name`:** `nameof(ASFPlus)` → `"ASFPlus"`, which changes the ASF `PluginsUpdateList` config key and release asset names. Documented as **BREAKING** in the proposal. `RepositoryName` stays `candelacode/ASFPlus`.
- **Docs rework:** rewrite `README.md` and `architecture.md` against the actual file tree; drop references to a `Candela.Plugin/` root and a `Properties/` folder; rename `PluginName`/artifact references to `ASFPlus`.
- **CI:** update `.github/workflows/ci.yml` and `publish.yml` for new paths/names; add a test step (`dotnet test`) to `ci.yml` since it currently only builds.
- **Submodule hygiene:** confirm `.gitmodules` lists `ArchiSteamFarm` and that `git status`/`git add .` do not include its contents; rely on the submodule entry rather than committing its files.
- **Spec sync:** update the two modified main specs on archive via the sync workflow; unit-test scenarios already map to existing main-spec scenarios, so no new capability is introduced.

## Risks / Trade-offs

- [Breaking change for existing ASF installs (config key, artifact names)] → Mitigation: document the new `PluginsUpdateList` key and release asset names in README and release notes.
- [Rename misses a reference (namespace, artifact, CI path)] → Mitigation: after rename, run a full build + `dotnet test` and grep for any lingering `ASFPlusPlugin`/`ASFPlus.Plugin` tokens; update `.github/workflows` accordingly.
- [Stale docs contradict code again] → Mitigation: docs are rewritten from the actual tree and verified against `dotnet build` output.
- [Submodule files accidentally committed] → Mitigation: verify `.gitignore`/submodule handling and check `git status` shows `ArchiSteamFarm` as a submodule reference, not a directory of files.

## Migration Plan

1. Rename files/folders with `git mv` (or plain rename for new/untracked paths), update csproj/slnx/props/workflows.
2. Update namespaces, `using`s, entry-point class/`Name`, and `InternalsVisibleTo`.
3. Rewrite README/architecture docs.
4. Build and run tests; fix any residual references.
5. Verify submodule is not staged; commit plugin files only.
6. Sync the modified specs on archive.
