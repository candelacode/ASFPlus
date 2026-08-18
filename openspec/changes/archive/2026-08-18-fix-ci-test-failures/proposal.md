## Why

The CI pipeline fails on the test step. After a clean build, `ArchiSteamFarm.dll` is absent from the test output directory, so almost every test that references ASF types throws `FileNotFoundException: ArchiSteamFarm`. Independently, `BotManagementService` throws `DirectoryNotFoundException` when the ASF `config` directory is absent, which fails `GetAllBotsStatusAsync_ReturnsList` in a clean checkout.

## What Changes

- **Fix the test project's ASF reference so `ArchiSteamFarm.dll` is copied to the test output.** The test project (`ASFPlus.Tests.csproj`) references `ArchiSteamFarm.csproj` with `ExcludeAssets="all" Private="False"`, which prevents the assembly from being copied to the output. Change this so the runtime assembly is present in the test output for both Debug and Release (and thus in CI).
- **Make `BotManagementService` tolerate a missing config directory.** `GetBotStates()` calls `Directory.GetFiles(configDirectory)` without guarding against the directory not existing. When the `config` directory is absent, the service SHALL return empty enabled/disabled sets (and thereby an empty status list) rather than throwing.
- **Verify CI:** `dotnet build` + `dotnet test --no-build` pass for both Debug and Release, matching the CI workflow.

## Capabilities

### New Capabilities
- *(none — no new behavior domains)*

### Modified Capabilities
- `bot-management`: the "Get all bots status" (and related status/state) behavior SHALL return empty results when the ASF `config` directory does not exist, instead of throwing `DirectoryNotFoundException`.

## Impact

- **Affected code**: `ASFPlus.Tests/ASFPlus.Tests.csproj` (ASF reference copy behavior), `ASFPlus/BotManagementService.cs` (guard `GetBotStates` against a missing config directory).
- **Tests**: existing `BotManagementServiceTests` and all ASF-referencing tests start passing in CI; add a test for the missing-config-directory case.
- **Behavior**: `BotManagementService` no longer throws when the config directory is absent (returns empty lists). No change for normal operation where the config directory exists.
