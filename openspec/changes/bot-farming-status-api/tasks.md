# Tasks

## 1. Farming transition tracking

- [x] 1.1 Add the per-bot farming/lifecycle transition tracker (loaded, logged on, disconnected, farming started/stopped/finished with farmed-something) and wire the plugin entry point to it via `IBotCardsFarmerInfo` plus the existing init/logon/disconnect handlers, without changing CS-scan behavior; verify with tracker unit tests covering each recorded transition, last-write-wins updates, and per-bot isolation.
- [x] 1.2 Verify the entry point still builds and existing plugin tests pass (`dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo`, then `dotnet test ASFPlus.Tests -c Release --no-build --nologo`); verify no existing endpoint/command behavior changed.

## 2. Farming status service and DTOs

- [x] 2.1 Add the farming-status request/response DTOs and the status service that resolves exact loaded bots and derives each entry's state (NotLoaded > NotConnected > Paused > Farming > Idle), remaining-work counts, current games, and `stateSinceUtc` from tracker + live module state; verify with unit tests for every derivation branch, queue/current-games mapping, state-since selection per state, and null state-since when nothing was observed.

## 3. FarmingStatus endpoint

- [x] 3.1 Add `POST /Api/BotManager/FarmingStatus` to `BotManagerController` (batch `{ botNames: [...] }`, one entry per bot, 400 for missing/empty list or invalid names mirroring the BadgeCrafting validation pattern) delegating to the new service; verify with controller tests for the success batch, NotLoaded entries inside a batch, and the 400 cases.
- [x] 3.2 Verify the endpoint is read-only and authenticated like sibling controllers (inherits `ArchiController`, performs no enable/disable/farming mutations); verify with a controller test asserting no bot-management calls occur and existing security-pattern tests still pass.

## 4. ArchiSteamFarm submodule bump

- [x] 4.1 Attempt the submodule bump from 7.0.0.12 to the current 7.0.1.x (7.0.1.4 known-good) and verify `dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo` plus the full `ASFPlus.Tests` run pass on the new pin; if either fails, revert the pin, keep 7.0.0.12, and record the failure in this task's completion note. (Done: pin verified on 7.0.1.4, then rebased onto the automation's 7.0.1.10 bump and re-verified there — final pin 7.0.1.10 `784b41ab8`, build and full suite pass; `.gitmodules` branch field left unchanged because upstream publishes version tags, not branches.)

## 5. Release bookkeeping and full verification

- [x] 5.1 Bump the plugin version in `Directory.Build.props` (1.0.0.4 → 1.1.0.0), add the `CHANGELOG.md` Added entry with compare links, and document the endpoint in `README.md` per this repo's release rules; verify version, changelog heading, and README section are mutually consistent. (Also updated `architecture.md` module layout/boundaries with the new tracker/service files.)
- [x] 5.2 Run the final gate: Release build warning-free and the full `ASFPlus.Tests` suite green on the final tree (including the submodule state decided in 4.1); verify `openspec validate bot-farming-status-api --strict` passes. (Final build shows only the pre-existing ASF-core NU1903 restore warnings; built plugin DLL verified at version 1.1.0.0.)

## Workflow follow-up

- Tag `v1.1.0.0` and publish the release once the maintainer is ready (tag body must match the bumped version).
- Archive the change after the project's review requirements are satisfied.
- Verify the archived result.
