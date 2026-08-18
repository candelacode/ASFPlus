## 1. Fix test project ASF reference

- [x] 1.1 In `ASFPlus.Tests/ASFPlus.Tests.csproj`, change the `ArchiSteamFarm.csproj` `ProjectReference` so the ASF assembly is copied to the test output: remove `ExcludeAssets="all" Private="False"` (or set `Private="True"`).
- [x] 1.2 Confirm the plugin project `ASFPlus/ASFPlus.csproj` keeps its `ExcludeAssets="all" Private="False"` ASF reference unchanged (plugin must not bundle ASF).

## 2. Make BotManagementService tolerate a missing config directory

- [x] 2.1 In `ASFPlus/BotManagementService.cs`, guard `GetBotStates()` so that when the config directory does not exist (use `Directory.Exists(configDirectory)`), it returns empty `Enabled`/`Disabled` sets instead of throwing `DirectoryNotFoundException`.

## 3. Unit tests

- [x] 3.1 Add a `BotManagementServiceTests` test asserting `GetAllBotsStatusAsync` returns empty enabled/disabled results when the config directory is absent.
- [x] 3.2 Run `dotnet test ASFPlus.slnx -c Debug` and confirm the previously failing tests (including `BotManagementServiceTests`, `ASFPlusUpdateTests`, `ASFPlusTests`, `BotManagerControllerTests`) now pass.

## 4. Verify CI command sequence

- [x] 4.1 Do a clean rebuild (remove test project `bin`/`obj`) and run `dotnet build "ASFPlus.slnx" -c Debug` then `dotnet test "ASFPlus.slnx" -c Debug --no-build --nologo`; confirm all pass.
- [x] 4.2 Repeat for `Release`: `dotnet build "ASFPlus.slnx" -c Release` then `dotnet test "ASFPlus.slnx" -c Release --no-build --nologo`; confirm all pass.
- [x] 4.3 Confirm the `.github/workflows/ci.yml` test step (which runs `dotnet test "ASFPlus.slnx" -c "${{ matrix.configuration }}" --no-build`) is correct as-is and needs no change.
