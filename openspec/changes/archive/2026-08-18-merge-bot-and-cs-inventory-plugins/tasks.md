## 1. Repo scaffolding

- [x] 1.1 Create `ASFPlusPlugin.slnx` solution referencing the plugin and test projects.
- [x] 1.2 Create `Directory.Build.props` with the 4-part `<Version>` (e.g. `0.1.0.0`) and signing settings, mirroring `CSInventory.Plugin`.
- [x] 1.3 Create `Directory.Packages.props` with the managed package versions (`System.Composition.AttributedModel`, `SteamKit2`, `Microsoft.AspNetCore.OpenApi`, `JetBrains.Annotations.Sources`, test packages).
- [x] 1.4 Add the `ArchiSteamFarm` git submodule (from `JustArchiNET/ArchiSteamFarm`) and `.gitmodules` matching the existing repos.
- [x] 1.5 Add `.gitignore`, `.editorconfig`, `.gitattributes`, `LICENSE.txt` mirroring `CSInventory.Plugin`.
- [x] 1.6 Add `build.bat` that builds the solution in Release and copies the plugin DLL into the ASF plugins directory.

## 2. Plugin source project (ASFPlusPlugin)

- [x] 2.1 Create `ASFPlusPlugin/ASFPlusPlugin.csproj` targeting `net10.0` as a library, referencing `ArchiSteamFarm.csproj` with `ExcludeAssets="all" Private="false"`, `System.Composition.AttributedModel`, `SteamKit2`, `Microsoft.AspNetCore.OpenApi`, `JetBrains.Annotations.Sources`, and `InternalsVisibleTo("ASFPlusPlugin.Tests")`; add the PostBuild copy of `$(TargetPath)` into `..\ArchiSteamFarm\ArchiSteamFarm\bin\Release|Debug\...\plugins\ASFPlusPlugin\`.
- [x] 2.2 Port `CSBotConfig.cs` verbatim into namespace `ASFPlus.Plugin` (pure `SendCSItems` parser, `internal static`).
- [x] 2.3 Port `CSItemUtilities.cs` verbatim into namespace `ASFPlus.Plugin` (`CSAppID`, `CSContextID`, `FilterCsItems`, `EvaluateMasterForForwarding`, `ForwardMasterDecision`).
- [x] 2.4 Port `CSItemForwarder.cs` verbatim into namespace `ASFPlus.Plugin` (`ForwardCsItemsToMaster`, `PerformStartupScan`).
- [x] 2.5 Create `ASFPlusPlugin.cs` entry point implementing `IASF`, `IBot`, `IBotConnection`, `IGitHubPluginUpdates`, `IBotModules`, `IBotTradeOfferResults` with `Name => "ASFPlusPlugin"` and `RepositoryName => "candelacode/ASFPlus"`; keep the `BotAdditionalProperties` and `BotStartupScanned` per-bot state dictionaries and the `OnASFInit`/`OnLoaded`/`OnBotDestroy`/`OnBotInitModules`/`OnBotLoggedOn`/`OnBotTradeOfferResults` handlers and the `IsSendCsItemsEnabled` helper.
- [x] 2.6 Port the overridden `IPluginUpdates.GetTargetReleaseURL` and `GetTargetReleaseURLInternalAsync` plus the internal `ParseTagAsVersion` method into the entry point.
- [x] 2.7 Create `BotManagementService.cs` in namespace `ASFPlus.Plugin` by porting the enable/disable/status/is-enabled logic (config dir = `Path.Combine(Directory.GetCurrentDirectory(), "config")`, `IgnoredFiles`, archive extraction/creation, `GetBotStates`).
- [x] 2.8 Create `BotManagerController.cs` with `[Route("Api/BotManager")]` exposing `Enable`, `Disable`, `IsEnabled/{botName}`, and `Status`, returning the same `GenericResponse`/`GenericResponse<T>`/`BotStatusResponse` shapes as the original BotManager controller.

## 3. Test project (ASFPlusPlugin.Tests)

- [x] 3.1 Create `ASFPlusPlugin.Tests/ASFPlusPlugin.Tests.csproj` as an xUnit project referencing the plugin project and the shared package versions.
- [x] 3.2 Port `BotManagementServiceTests.cs` (enable/disable/status/is-enabled service behavior).
- [x] 3.3 Port `BotControllerTests.cs` (controller endpoint responses, including empty-name 400s and not-found 404).
- [x] 3.4 Port `ASFPlusPluginTests.cs` (SendCSItems parsing, CS item filtering, master evaluation).
- [x] 3.5 Port `ASFPlusPluginUpdateTests.cs` (tag-version parsing scenarios).
- [x] 3.6 Run `dotnet test -c Release` and ensure all tests pass.

## 4. Docs

- [x] 4.1 Write `README.md` describing ASFPlus features, `/Api/BotManager` endpoints, `SendCSItems` config, installation, auto-update (`PluginsUpdateList` key `ASFPlusPlugin`), and building.
- [x] 4.2 Write `architecture.md` covering project layout, module boundaries, ASF plugin interfaces, build/release mechanics, and contributor notes.
- [x] 4.3 Verify `architecture.md` documents the `v`/`V` tag-prefix and 4-part version requirements for releases.

## 5. CI / Release

- [x] 5.1 Add `.github/workflows/ci.yml` running build + tests on `ubuntu-latest`, `macos-latest`, and `windows-latest`.
- [x] 5.2 Add `.github/workflows/publish.yml` that builds the tagged release, generates `SHA512SUMS`, and publishes `ASFPlusPlugin.zip` (plus per-OS zips) to a non-prerelease GitHub release.
- [x] 5.3 Add `.github/workflows/bump-asf-reference.yml` and Renovate config for submodule updates.
- [x] 5.4 Add the standard `.github` community files (`CONTRIBUTING.md`, `SECURITY.md`, `SUPPORT.md`, `CODE_OF_CONDUCT.md`, `PULL_REQUEST_TEMPLATE.md`, `RELEASE_TEMPLATE.md`, `FUNDING.yml`).
- [x] 5.5 Run `dotnet build -c Release` and confirm the plugin DLL is copied into the ASF `plugins/ASFPlusPlugin/` folder.
