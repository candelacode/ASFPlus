## 1. Rename solution and project files

- [x] 1.1 Rename `ASFPlusPlugin.slnx` to `ASFPlus.slnx` (use `git mv` to preserve history) and update folder/project paths inside to `ASFPlus/` and `ASFPlus.Tests/`.
- [x] 1.2 Rename folder `ASFPlusPlugin/` to `ASFPlus/` and `ASFPlusPlugin.csproj` to `ASFPlus.csproj`; update the internal assembly name and paths.
- [x] 1.3 Rename folder `ASFPlusPlugin.Tests/` to `ASFPlus.Tests/` and `ASFPlusPlugin.Tests.csproj` to `ASFPlus.Tests.csproj`; update the `<ProjectReference>` to the renamed source project.
- [x] 1.4 Rename the plugin entry file `ASFPlusPlugin.cs` to `ASFPlus.cs` and the test files as needed to match class names (`ASFPlusPluginTests.cs` → `ASFPlusTests.cs`, `ASFPlusPluginUpdateTests.cs` → `ASFPlusUpdateTests.cs`).
- [x] 1.5 Update `Directory.Build.props`: set `PluginName` to `ASFPlus` and update `Description`/`PackageProjectUrl` references from `ASFPlusPlugin` to `ASFPlus`.
- [x] 1.6 Update `build.bat`: rename `PLUGIN_NAME` and any `%PLUGIN_NAME%` artifact references to `ASFPlus`.
- [x] 1.7 Verify the solution loads: `dotnet build ASFPlus.slnx -c Release` succeeds before proceeding.

## 2. Update namespaces and references

- [x] 2.1 Change the source namespace from `ASFPlus.Plugin` to `ASFPlus` in every `.cs` file under `ASFPlus/` and update all `using ASFPlus.Plugin;` directives accordingly.
- [x] 2.2 Change the test namespace from `ASFPlusPlugin.Tests` to `ASFPlus.Tests` in every `.cs` file under `ASFPlus.Tests/` and update all `using` directives.
- [x] 2.3 Update `<InternalsVisibleTo>` in `ASFPlus/ASFPlus.csproj` from `ASFPlusPlugin.Tests` to `ASFPlus.Tests`.
- [x] 2.4 Rename the entry-point class `ASFPlusPlugin` to `ASFPlus` in `ASFPlus.cs` and change `Name => nameof(ASFPlusPlugin)` to `Name => nameof(ASFPlus)` (yields `"ASFPlus"`).
- [x] 2.5 Confirm `RepositoryName` remains `"candelacode/ASFPlus"`; update any `typeof(ASFPlusPlugin)` assembly-version references to `typeof(ASFPlus)`.
- [x] 2.6 Grep the repo (excluding `ArchiSteamFarm/`, `bin`, `obj`) for remaining `ASFPlusPlugin`/`ASFPlus.Plugin`/`ASFPlusPlugin.Tests` tokens and fix any that are not intentionally historical.

## 3. Update CI / release workflows

- [x] 3.1 Update `.github/workflows/ci.yml` paths for the renamed solution and add a `dotnet test` step (currently it only builds).
- [x] 3.2 Update `.github/workflows/publish.yml` to produce the renamed release artifact `ASFPlus.zip` containing `ASFPlus.dll` and update `SHA512SUMS` generation accordingly.
- [x] 3.3 Update `.github/workflows/bump-asf-reference.yml` and Renovate config for the renamed solution path if referenced.

## 4. Update documentation

- [x] 4.1 Rewrite `README.md`: use `ASFPlus` naming, update the `PluginsUpdateList` key from `ASFPlusPlugin` to `ASFPlus`, correct the project layout, and fix stale references to `Candela.Plugin/` and `Properties/`.
- [x] 4.2 Rewrite `architecture.md`: document the actual tree (`ASFPlus/`, `ASFPlus.Tests/`, no `Properties/`), rename module/entry references to `ASFPlus`, and keep the auto-update, build, and release mechanics accurate.
- [x] 4.3 Verify the docs no longer reference a non-existent `Candela.Plugin/` root or `Properties/` folder.

## 5. Unit tests

- [x] 5.1 Ensure all existing tests build and pass after the rename: run `dotnet test ASFPlus.slnx -c Release`.
- [x] 5.2 Rename test classes/methods to match the `ASFPlus` identity where the entry point or `Name` is asserted.
- [x] 5.3 Add a test asserting the plugin's public `Name` equals `"ASFPlus"` and `RepositoryName` equals `"candelacode/ASFPlus"`.
- [x] 5.4 Review existing `ASFPlusTests`, `ASFPlusUpdateTests`, `BotManagementServiceTests`, and `BotManagerControllerTests` for coverage gaps against the current behavior and add any missing unit tests (e.g., trade-notification logging, startup-scan master validation, bot enable/disable error paths).

## 6. Submodule hygiene and final verification

- [x] 6.1 Confirm `.gitmodules` declares the `ArchiSteamFarm` submodule and that its files are never added to the index; verify `git status` shows `ArchiSteamFarm` as a submodule reference only.
- [x] 6.2 Run `dotnet build ASFPlus.slnx -c Release` and `dotnet test ASFPlus.slnx -c Release`; confirm all pass.
- [x] 6.3 Grep the repo (excluding `ArchiSteamFarm/`, `bin`, `obj`) for any lingering `ASFPlusPlugin` tokens and confirm none remain.
- [x] 6.4 Verify `git status` lists only the plugin files/docs/workflows changes and does not include any `ArchiSteamFarm` contents before commit.
