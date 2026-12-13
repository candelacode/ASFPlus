# Proposal

## Why

ArchiSteamFarm 7.x is the current major release family (7.0.0.11, stable since 2026-11-29) with breaking plugin API changes. ASFPlus 1.1.0.0 targets the last 6.x stable (6.3.11.7) and fails to load on ASF 7, because V7 removed obsolete APIs and changed plugin interface signatures. Shipping a stable dual-asset release avoids a hard break for users on auto-update.

## What Changes

- Advance the `ArchiSteamFarm` submodule from 6.3.11.7 to `7.0.0.11` (now the ASF 7 stable; verified the `7.0.0.9`→`7.0.0.11` delta contains no plugin API changes, so the advance is mechanical).
- Migrate ASFPlus plugin signatures to the V7 API:
  - `Task OnLoaded()` → `OnLoaded(CancellationToken)` (and any other implemented async members gaining `CancellationToken`).
  - `IBotCommand2` → `IBotCommand`, `IBotTradeOffer2`-family → original names (drop the `2`).
  - Update extracted standalone enum references; replace removed obsolete API uses.
- Retarget to .NET 11 per ASF V7 requirements.
- **BREAKING**: publish dual release assets (`ASFPlus-V6.zip` for existing 6.x users, `ASFPlus-V7.zip` for 7.x) following the ASF recommended pattern, so ASF auto-update migrates users smoothly.
- Bump ASFPlus version (minor or major) accompanying the migration.

## Capabilities

### New Capabilities

None. No new user-facing behavior; this is a compatibility migration.

### Modified Capabilities

- `github-autoupdate`: release asset layout changes from a single zip to versioned `V6`/`V7` zips so each ASF family resolves its matching artifact.

## Impact

- `ArchiSteamFarm` submodule pin, `ASFPlus/ASFPlus.cs` (interface list, `OnLoaded`, command/trade-offer handlers), enum usages across commands, `.csproj` target framework, release workflow (dual zips), `github-autoupdate` spec.
