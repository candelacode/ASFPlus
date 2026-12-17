# Friend Invite Specification

## Purpose

Defines the friend-invite command that lets a bot send a Steam friend invite to a numeric SteamID (in particular the steam-cards-bot account), so later trade offers are not rejected for missing friendship. Already-friends targets short-circuit to success without a duplicate invite.

## Requirements

### Requirement: Add friend command

The plugin SHALL respond to the `ADDFRIEND` command sent to a bot with a target bot name and a numeric SteamID, causing the target bot to invite that SteamID as a Steam friend. Example: `ADDFRIEND TestBot 76561198000000042` makes `TestBot` invite `76561198000000042`.

#### Scenario: Invite sent to non-friend

- **WHEN** a user with Master access sends `ADDFRIEND <botName> <steamId>` to a connected bot
- **AND** the named bot exists and the SteamID is neither itself nor already a friend (or pending invite)
- **THEN** the plugin sends exactly one friend invite to that SteamID
- **AND** responds `<bot> OK`

#### Scenario: Already friends short-circuits

- **WHEN** a user with Master access sends `ADDFRIEND <botName> <steamId>`
- **AND** the SteamID is already a friend of the bot or an invite is already pending
- **THEN** the plugin sends no new invite
- **AND** responds `<bot> OK (already friends)`

#### Scenario: Bot is not connected

- **WHEN** the `ADDFRIEND` command targets a bot that is not connected and logged on
- **THEN** the plugin responds `<bot> Error: Bot is not connected.`
- **AND** sends no invite

#### Scenario: Unknown target bot

- **WHEN** the `ADDFRIEND` command names a bot that does not exist or is not loaded in ASF
- **THEN** the plugin responds `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).`
- **AND** sends no invite

#### Scenario: Malformed arguments

- **WHEN** a user sends `ADDFRIEND` with a missing bot name, a missing SteamID, a non-numeric SteamID, or zero as the SteamID
- **THEN** the plugin responds `<bot> Usage: ADDFRIEND <botName> <steamId>`
- **AND** sends no invite

#### Scenario: Self-invite rejected

- **WHEN** the requested SteamID equals the target bot's own SteamID
- **THEN** the plugin responds `<bot> Error: Cannot add itself as a friend.`
- **AND** sends no invite

#### Scenario: Invite dispatch failure

- **WHEN** the Steam friend invite cannot be dispatched
- **THEN** the plugin responds `<bot> Error: <reason>` naming the cause
- **AND** never reports `OK` for a failed invite

#### Scenario: Insufficient access

- **WHEN** a user without Master access sends `ADDFRIEND`
- **THEN** the plugin does not execute the invite
- **AND** ASF rejects the command as unauthorized

### Requirement: Machine-readable reply contract for automation

Every reply SHALL be prefixed with the target bot name in angle brackets (`<bot> ...`) so callers can detect bot-name mismatches; unknown-target failures SHALL use the requested bot name, and usage replies keep the receiving bot's name. Success SHALL be detectable by `OK` without `Error:` (case-insensitive), covering `<bot> OK` and `<bot> OK (already friends)`. Failure SHALL be detectable by `Error:` (case-insensitive). The contract SHALL remain human-readable for manual ASF command use.

#### Scenario: Caller detects success

- **WHEN** steam-tools receives a reply containing `OK` and no `Error:`
- **THEN** it treats the friend-invite step as successful

#### Scenario: Caller detects already-friends success

- **WHEN** steam-tools receives `<bot> OK (already friends)`
- **THEN** it treats the friend-invite step as successful and records that no new invite was sent

#### Scenario: Caller detects failure

- **WHEN** steam-tools receives a reply containing `Error:`
- **THEN** it fails the friend-invite step with the text after `Error:` as the reason

#### Scenario: Unloaded target failure names the requested bot

- **WHEN** `ADDFRIEND` or `FRIENDSTATUS` names a bot that is not loaded in ASF and another connected bot handles the command
- **THEN** the reply prefix is the requested bot name (`<requestedBot> Error: Bot not found ...`), not the receiving bot's name, and automation attributes the failure to the requested bot

### Requirement: Friend relationship status command

The plugin SHALL respond to `FRIENDSTATUS <botName> <steamId>` (Master access) with the target bot's current Steam friend relationship as `<botName> <Relationship>` using stable tokens `Friend`, `RequestInitiator`, `RequestRecipient`, `None`, `Blocked`, `Ignored`, `Suggested`, or `Unknown`. It SHALL use the same bot resolution and argument validation as `ADDFRIEND`, and failure replies SHALL be `<botName> Error: <reason>`.

#### Scenario: Reports an existing friendship

- **WHEN** a user with Master access sends `FRIENDSTATUS <botName> <steamId>` and the SteamID is a friend of the named bot
- **THEN** the plugin responds `<botName> Friend`
- **AND** performs no friend-state change

#### Scenario: Reports a pending outgoing invite

- **WHEN** the named bot has a pending outgoing invite to the SteamID
- **THEN** the plugin responds `<botName> RequestInitiator`

#### Scenario: Reports another relationship state

- **WHEN** the named bot's relationship to the SteamID is none, blocked, ignored, suggested, or an incoming request
- **THEN** the plugin responds `<botName> <Relationship>` with the matching stable token

#### Scenario: Bot is not connected

- **WHEN** `FRIENDSTATUS` targets a bot that is not connected and logged on
- **THEN** the plugin responds `<botName> Error: Bot is not connected.`
- **AND** reports no relationship

#### Scenario: Unknown target bot uses requested name

- **WHEN** `FRIENDSTATUS` names a bot that does not exist or is not loaded in ASF
- **THEN** the plugin responds `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).`
- **AND** reports no relationship

#### Scenario: Malformed arguments

- **WHEN** a user sends `FRIENDSTATUS` with a missing bot name, missing SteamID, non-numeric SteamID, or zero SteamID
- **THEN** the plugin responds `<bot> Usage: FRIENDSTATUS <botName> <steamId>`
- **AND** reports no relationship

#### Scenario: Insufficient access

- **WHEN** a user without Master access sends `FRIENDSTATUS`
- **THEN** the plugin does not execute the query
- **AND** ASF rejects the command as unauthorized
