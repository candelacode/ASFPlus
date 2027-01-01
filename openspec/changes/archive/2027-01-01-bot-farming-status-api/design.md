# Design

See proposal.md for motivation. Evidence base: SteamTools derives farming
state today from the localized ASF `status` command text (Spanish markers,
throws on transitional output) with per-bot polling; ASF logs of
2027-01-01 show batch bot starts staggered ~10s apart, bots whose farming
module finishes immediately with nothing to farm, and farming bots flapping
through recalculation windows that read idle transiently.

## Context

- The plugin entry point (`ASFPlus.cs`) already implements `IASF`, `IBot`,
  `IBotConnection`, `IBotCommand`, `IBotModules`, `IBotTradeOfferResults`,
  `IGitHubPluginUpdates`. Per-bot in-memory state precedent:
  `BotStartupScanned` (`ConcurrentDictionary<string, bool>` guarded CS scan).
- `Bot.CardsFarmer` is public in the pinned ASF (7.0.0.12):
  `NowFarming`, `Paused`, `GamesToFarmReadOnly`,
  `CurrentGamesFarmingReadOnly`; `Game` exposes `AppID`, `GameName`,
  `CardsRemaining`, `HoursPlayed`.
- `IBotCardsFarmerInfo` in the pinned ASF provides `OnBotFarmingStarted`,
  `OnBotFarmingStopped`, `OnBotFarmingFinished(bot, farmedSomething)`;
  started fires only when there is valid work, and finished fires also when
  there is nothing to idle (`farmedSomething == false`).
- Controllers inherit `ArchiController` (global `/Api` auth). Existing
  patterns to mirror: `BotConfigController` `POST Status` with
  `{ botNames: [...] }` request DTO, `BadgeCraftingEndpointService` exact
  loaded-bot resolution (`Bot.GetBot`, no wildcards) and 400/404/409/503
  mapping, `BotConfigRequestValidator` bot-name validation.
- `BotManagerController` currently serves file-archive state only
  (`BotManagementService`); runtime farming state is a different source
  (live `Bot` objects), so it gets its own service rather than extending
  the file-based one.

## Goals / Non-Goals

**Goals:**

- One batch call returns every requested bot's structured farming state,
  including plugin-observed transition timestamps.
- Nothing-to-farm is reported authoritatively (idle + empty queue +
  last finish farmed nothing), removing client-side sustained-idle
  heuristics.
- Zero behavior change to existing endpoints, commands, CS forwarding, and
  archive-based enable/disable.

**Non-Goals:**

- No wait/long-poll endpoint in this iteration; clients poll the snapshot
  at their own cadence (state timestamps make that cheap and reliable).
- No change to how bots are enabled/disabled (archive extraction remains;
  ASF's config watcher still loads/unloads bots).
- No SteamTools changes here; consumption lands in the follow-up change in
  that repository after this publishes.

## Decisions

### 1. Transition tracking in a dedicated static tracker fed by plugin events

A new internal `FarmingStateTracker` (new file) holds a
`ConcurrentDictionary<string, BotFarmingRecord>` keyed by bot name,
following the `BotStartupScanned` precedent of entry-level per-bot state.
The entry point delegates: `IBot.OnBotInit` → loaded-at,
`IBotConnection.OnBotLoggedOn` → last-logged-on (existing handler extended,
CS scan behavior unchanged), `OnBotDisconnected` → last-disconnected,
`IBotCardsFarmerInfo` events → farming started/stopped/finished (+
`farmedSomething`). Records are keyed by name and retained after unload
(small, bounded by bot count); reads merge record + live state. The tracker
is static so the controller/service can read it without depending on the
entry instance, and is directly unit-testable (tests already have
`InternalsVisibleTo`).

Alternative considered: query-time-only derivation from live `CardsFarmer`
with no event tracking. Rejected: it cannot supply transition timestamps or
the finished-without-farming signal, which are the point of the endpoint.

### 2. State derivation precedence and `stateSinceUtc`

Live derivation order: not loaded → `NotLoaded`; not
`IsConnectedAndLoggedOn` → `NotConnected`; `CardsFarmer.Paused` →
`Paused`; `CardsFarmer.NowFarming` → `Farming`; otherwise `Idle`.
`stateSinceUtc` is the last recorded transition relevant to the derived
state: farming → last started (fallback last logged on / loaded); idle →
latest of stopped/finished/logged-on; paused/not-connected → latest
recorded transition of any kind; null when nothing was recorded. It is
nullable by design: a fabricated "now" would falsely imply a sustained
state, which is exactly the misjudgment clients must avoid.

### 3. Endpoint shape mirrors BotConfig Status

`POST /Api/BotManager/FarmingStatus` with `{ botNames: [...] }` (new DTOs
file, mirroring `BadgeCraftingApiModels`), returning
`GenericResponse<IReadOnlyDictionary<string, BotFarmingStateResponse>>`.
State values are strings (`Farming`, `Idle`, ...) to avoid enum
serialization coupling to ASF's JSON settings; clients map unknown strings
to their unknown state. Validation: missing/empty list or any invalid bot
name → 400 (whole request, fail fast like BadgeCrafting). Unknown or
unloaded names in a valid batch still get entries (`NotLoaded`) so one bad
name never fails a snapshot for 40 good bots. Live collections are copied
(`ToList()`) before mapping, never enumerated lazily in the response.

### 4. Submodule bump attempted in this change

Update the `ArchiSteamFarm` submodule pin from 7.0.0.12 to the current
7.0.1.x (7.0.1.4 known good in the standalone checkout). Verified
beforehand: `CardsFarmer.cs` differs by one blacklist appId and
`Plugins/Interfaces` is identical between the two, so the surface this
feature uses (`CardsFarmer` properties, `IBotCardsFarmerInfo`,
`IBotConnection`) is stable. The bump lands only if the Release build and
full plugin test suite pass on it; otherwise the pin stays and the task
records why.

### 5. Release mechanics per repo rules

Minor version bump (additive feature, e.g. `1.0.0.4` → `1.1.0.0`) in
`Directory.Build.props`, `CHANGELOG.md` entry under Added, and a README
section documenting the endpoint (both files mandatory per `AGENTS.md`).
No config format or existing API changes, so no migration notes needed.

## Risks / Trade-offs

- Tracker timestamps depend on the plugin being loaded when transitions
  happen; bots that loaded/farmed before plugin load report nulls until
  their next transition. → Accepted and spec'd (null, never fabricated);
  live fields (state, queue, current games) are always accurate.
- Reading `CardsFarmer` collections from an IPC thread while ASF mutates
  them → copy immediately and tolerate races; these are best-effort
  snapshots, and clients already treat missing/unknown conservatively.
- `IBotCardsFarmerInfo` finished(false) also covers "idling unavailable"
  (e.g. disconnected interruptions), not only truly-empty queues → the DTO
  carries queue/games counts separately so clients can distinguish
  "finished, nothing farmed, queue empty" from transient unavailability.
- Submodule bump could surface unrelated compile breaks in existing plugin
  code → gated on full build + test suite; fallback is keeping the pin.

## Migration Plan

Additive endpoint: deploy by publishing the new plugin version (existing
tag/release flow). SteamTools consumption follows in its own change after
this publishes. Rollback: revert to the previous plugin release; the
endpoint disappears and no deployed consumer depends on it yet.
