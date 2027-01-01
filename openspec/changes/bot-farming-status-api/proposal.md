# Proposal

## Why

External clients (SteamTools) currently determine whether a bot is farming by
executing ASF's localized `status` text command and parsing the result —
fragile across locales (markers are Spanish strings), failing on transitional
states, and requiring one command call per bot per poll. The plugin runs
inside ASF with direct access to each bot's cards-farming module and to the
`IBotCardsFarmerInfo` lifecycle callbacks (started / stopped / finished,
including the authoritative "nothing to farm" finish), so it can serve this
state structurally, in one batch call, with the transition timestamps clients
currently have to infer from their own polling.

## What Changes

- Add an authenticated IPC endpoint `POST /Api/BotManager/FarmingStatus`
  accepting `{ botNames: [...] }` and returning one structured farming-state
  entry per requested bot: loaded/connected flags, farming state
  (`Farming` / `Idle` / `Paused` / `NotConnected` / `NotLoaded` / `Unknown`),
  queue and remaining-work counts, currently farming games, and
  plugin-observed transition timestamps (loaded, logged on, farming
  started/stopped/finished, plus whether the last finish farmed anything).
- The plugin entry point implements `IBotCardsFarmerInfo` and records
  per-bot lifecycle/farming transitions (init, logged on, disconnected,
  farming started/stopped/finished) alongside the live cards-farming state
  read at request time. Existing behavior (CS scan, trade forwarding,
  commands, bot archive management) is unchanged.
- Attempt to bump the `ArchiSteamFarm` submodule pin from 7.0.0.12 to the
  current 7.0.1.x line in the same change; the farming and plugin-interface
  surface used here is verified unchanged between the two (the only
  `CardsFarmer` delta upstream is one blacklist appId). If the bump build or
  tests fail, keep the current pin and record that in the change.
- Version bump with `CHANGELOG.md` and `README.md` entries per this repo's
  release rules. The new endpoint is additive and backward compatible.

## Capabilities

### New Capabilities

- `bot-farming-status-api`: structured per-bot farming state over IPC,
  including live cards-farming state and plugin-observed transition
  timestamps, for batch queries by authenticated clients.

### Modified Capabilities

None. `bot-management` (archive-based enable/disable/status) requirements
are unchanged; the new endpoint is additive under `/Api/BotManager`.

## Impact

- Affected plugin code: entry point (new `IBotCardsFarmerInfo`
  implementation + per-bot transition tracking), `BotManagerController`
  (new action), a new farming-status service/DTOs, tests mirroring the
  existing controller/service test patterns.
- API: one new additive authenticated endpoint; no existing route, payload,
  command syntax, or config format changes.
- Dependencies: `ArchiSteamFarm` submodule pin (7.0.0.12 → current 7.0.1.x)
  attempted in this change; no new package dependencies.
- Downstream: SteamTools will consume this endpoint in a follow-up change
  in its own repository, replacing localized `status`-text parsing for
  farmer decisions. This change must land and publish first.
