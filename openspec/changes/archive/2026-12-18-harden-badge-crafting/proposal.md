# Proposal

## Why

Level-up runs succeed, but the logs look like a failure: when a craft target runs out of card sets, Steam answers the extra probe with HTTP 500, and the plugin lets ASF retry that response five times and log six WARN lines per probe (17 lines total). In the observed runs (`Crafted 30/32` and `Crafted 30/38`) that produced dozens of warnings and seconds of pointless retries per exhausted target.

Separately, steam-tools triggers crafting through `/Api/Command` with a raw `CRAFTBADGES <bot> <count>` string and parses the text reply. That path is harder to validate and cannot carry a real structured result or timeout/cancellation contract, and the shared ASF HTTP client currently falls back to the 100-second default timeout, which is tight for long crafting runs.

## What Changes

- Handle a rejected `ajaxcraftbadge` response as a single craft attempt: stop ASF from retrying and warning on expected 4xx/5xx rejections, treat the target as exhausted for the invocation, and keep continuing with the other targets.
- Return a structured craft outcome (crafted, attempted, rejected/exhausted counts) and log one summary line per craft run instead of per-retry warnings.
- Propagate cancellation through the craft command, crafting loop, delay, and Steam HTTP calls; stop issuing new attempts once cancelled.
- Add an authenticated ASF IPC endpoint `POST /Api/BadgeCrafting/Craft` accepting an exact validated bot name and optional count, returning structured crafted/attempted/rejected counts and safe HTTP errors; share the core crafting logic with `CRAFTBADGES`.
- Keep the existing `CRAFTBADGE`/`CRAFTBADGES`/`CB` command names, access checks, and machine-readable reply format unchanged for manual callers.
- Cover the change with unit/controller/security tests, architecture and README notes, and a CHANGELOG/version update.

## Capabilities

### New Capabilities

- `badge-crafting-api`: authenticated plugin endpoint for structured badge crafting by exact bot name and optional count.

### Modified Capabilities

- `badge-crafting`: rejected craft attempts are handled as single-attempt target exhaustion without repeated retries or warning noise; crafting is cancellable and reports structured counts while preserving the command reply contract.

## Impact

- ASFPlus code: `BadgeCraftingCommand.cs`, `BadgeCraftingWebRequest.cs`, `ASFPlus.cs`, new badge-crafting API controller/models, and related tests.
- Documentation/release: `architecture.md`, `README.md`, `CHANGELOG.md`, `Directory.Build.props`.
- Existing `/Api/BotManager` and `/Api/BotConfig` endpoints and the existing `CRAFTBADGES` command syntax/reply contract remain compatible.
- No change to the Steam bulk multi-level crafting API (`levels` > 1), gamecards scanning, or the CS item startup scan in this change.
