## Context

See proposal.md - Why. Two independent defects break the CI test step. (1) The test project `ASFPlus.Tests/ASFPlus.Tests.csproj` references `ArchiSteamFarm.csproj` with `ExcludeAssets="all" Private="False"`, so `ArchiSteamFarm.dll` is never copied to the test output; at test runtime the CLR cannot resolve ASF types (`Asset`, `Bot`, `EAccess`, `GenericResponse`, `ArchiController`, ...), producing `FileNotFoundException`. (2) `BotManagementService.GetBotStates()` calls `Directory.GetFiles(configDirectory)` with no existence guard, so a missing `config` directory throws `DirectoryNotFoundException` for the status tests.

## Goals / Non-Goals

**Goals:**
- Make `ArchiSteamFarm.dll` available in the test output directory so all ASF-referencing tests run in Debug and Release (and in CI's `dotnet test --no-build`).
- Make `BotManagementService` return empty status lists when the `config` directory is absent, instead of throwing.
- Add a test covering the missing-config-directory case.
- Verify the exact CI command (`dotnet build` then `dotnet test --no-build`) passes for both configurations.

**Non-Goals:**
- No behavior change to bot management when the `config` directory exists (normal operation is unchanged).
- No change to the plugin project's (`ASFPlus.csproj`) ASF reference — the plugin must still avoid bundling ASF (ASF provides it at plugin runtime).

## Decisions

- **Test project: reference ASF for copy-local.** Change the test project's `ArchiSteamFarm.csproj` `ProjectReference` from `ExcludeAssets="all" Private="False"` to a normal copy-local reference (remove `ExcludeAssets="all"` and `Private="False"`, or set `Private="True"`), so `ArchiSteamFarm.dll` (and its compile assets) are copied into the test output. The plugin project keeps `ExcludeAssets="all" Private="False"` since ASF supplies the assembly at plugin runtime and the plugin must not bundle it. Alternative considered: copying ASF's DLL via a build target — rejected as more brittle than a plain copy-local reference.
- **Service: guard the config directory.** In `BotManagementService.GetBotStates()`, check `Directory.Exists(configDirectory)` and return empty `Enabled`/`Disabled` sets when it is absent, rather than letting `Directory.GetFiles` throw. This is a minimal, defensive guard.
- **Test:** add a `BotManagementServiceTests` case that confirms `GetAllBotsStatusAsync` returns empty lists when the config directory is missing. Since the service derives the config path from the current directory, the test covers the "no config dir" branch directly (the existing `GetAllBotsStatusAsync_ReturnsList` test assumes a present directory, which is why it only passed when a `config` folder happened to exist in the output).
- **Verification:** run the exact CI sequence `dotnet build -c Debug`, `dotnet test --no-build -c Debug` and the same for `Release`, plus a `git clean`-style check that no stale DLLs mask the fix.

## Risks / Trade-offs

- [Copying ASF's full assembly/asset set into test output increases output size] → Mitigation: acceptable for a test project; correctness over size.
- [The config-dir guard could mask a genuine misconfiguration in production] → Mitigation: the guard only returns empty when the directory is genuinely absent; when present, behavior is unchanged and still reports real errors.
- [Stale output masks the fix locally] → Mitigation: verify with a clean rebuild (remove test `bin`/`obj`) and via CI's `--no-build`.

## Migration Plan

1. Update `ASFPlus.Tests/ASFPlus.Tests.csproj` ASF reference to copy local.
2. Add the `Directory.Exists(configDirectory)` guard in `BotManagementService.GetBotStates()`.
3. Add the missing-config-directory unit test.
4. Clean rebuild + run `dotnet test` for Debug and Release, including the `--no-build` path.
5. Confirm the CI workflow's exact commands pass.
