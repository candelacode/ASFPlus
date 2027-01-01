# Bot Farming Status Api Specification

## Purpose

Serve structured, locale-independent per-bot farming state over the authenticated IPC API — live cards-farming state plus plugin-observed transition timestamps — so external clients stop inferring farming status from localized command text and self-made polling heuristics.

## Requirements

### Requirement: Batch farming status query

The system SHALL expose an authenticated endpoint that accepts a list of bot names and returns exactly one farming-state entry per requested bot in a single response. A missing/empty bot list or an invalid bot name SHALL be rejected as a bad request without querying any bot.

#### Scenario: Batch query returns an entry per requested bot
- **WHEN** an authenticated client requests farming status for three bot names
- **THEN** the response contains exactly three entries, one per requested bot

#### Scenario: Empty request is rejected
- **WHEN** the request body has a missing or empty bot name list
- **THEN** the endpoint responds with a bad request and no per-bot entries

### Requirement: Farming state derivation

Each entry SHALL report one farming state derived from the bot's live state: `NotLoaded` when no loaded bot matches the name, `NotConnected` when the bot is not connected and logged on, `Paused` when farming is paused, `Farming` when the bot is currently farming, and `Idle` otherwise. Unknown names SHALL be reported as `NotLoaded` entries in batch responses, not as request errors.

#### Scenario: Farming bot reports Farming
- **WHEN** a loaded, connected bot is currently farming cards
- **THEN** its entry reports `Farming`

#### Scenario: Connected bot with nothing in progress reports Idle
- **WHEN** a loaded, connected bot is neither farming nor paused
- **THEN** its entry reports `Idle`

#### Scenario: Unloaded or unknown bot reports NotLoaded
- **WHEN** a requested name matches no loaded bot (including archived/disabled bots)
- **THEN** its entry is present with `NotLoaded` and the rest of the batch still succeeds

#### Scenario: Disconnected bot reports NotConnected
- **WHEN** a loaded bot exists but is not connected and logged on
- **THEN** its entry reports `NotConnected`

### Requirement: Remaining work and current games

Each entry SHALL report the bot's remaining farming work from its live farming queue: queue size, games remaining, total cards remaining, and the currently farming games with their app id, name, cards remaining, and hours played. A bot with nothing to farm SHALL report zero remaining work and no current games.

#### Scenario: Farming bot reports queue and current games
- **WHEN** a farming bot has games in its queue and is playing one now
- **THEN** its entry reports the queue size, remaining games/cards, and the current game details

#### Scenario: Nothing-to-farm bot reports zero work
- **WHEN** a connected bot's farming queue is empty
- **THEN** its entry reports zero queue size, zero games and cards remaining, and no current games

### Requirement: Plugin-observed transition timestamps

Each entry SHALL include when the reported state began (`stateSinceUtc`, null when the plugin has observed no transition for the bot) and the most recent observed lifecycle moments: bot loaded, last logged on, farming started, farming stopped, and farming finished. The last finish SHALL also report whether it farmed anything, so `Idle` plus a finished-without-farming record is an authoritative nothing-to-farm signal.

#### Scenario: Farming start is timestamped
- **WHEN** a bot transitions into farming after the plugin loaded
- **THEN** its entry reports `Farming` with `stateSinceUtc` at or after the farming-start moment

#### Scenario: Nothing-to-farm finish is authoritative
- **WHEN** a bot's farming module finishes having farmed nothing
- **THEN** its entry reports `Idle`, a finish timestamp, and last-finish-farmed-something as false

#### Scenario: No observed transition yet yields null stateSince
- **WHEN** no lifecycle or farming transition has been observed for a bot since plugin load
- **THEN** its entry reports a null `stateSinceUtc` instead of a fabricated time

### Requirement: Read-only status queries

Querying farming status SHALL NOT start or stop farming, enable or disable bots, or otherwise mutate bot state. Repeated identical queries against an unchanged bot SHALL return equivalent entries.

#### Scenario: Query does not change bot state
- **WHEN** a client queries farming status for a farming bot
- **THEN** the bot keeps farming and its reported state is unchanged by the query itself
