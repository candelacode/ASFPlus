# Design

## Context

See `proposal.md` for motivation. `ADDFRIEND` is dispatched from `ASFPlus.OnBotCommand` through `FriendInviteCommand.ResponseAddFriend`. It parses `<botName> <steamId>` via `TryParseAddFriendArgs`, resolves loaded bots with `Bot.GetBots(botName)`, and fans out per bot with `Utilities.InParallel`. When `Bot.GetBots` returns no bots (for example, the target is disabled/zipped and therefore not loaded by ASF), the current code calls `FormatBotNotFound(bot.BotName)` where `bot` is the receiving bot, producing `<jkarloscan> Bot not found.`. That names the wrong bot and hides that the requested target is not loaded/disabled. ASFPlus currently has no read command exposing `SteamFriends.GetFriendRelationship`, so steam-tools cannot confirm an invite was accepted.

ASFPlus reply conventions are `<botName> ...` with `<bot> OK` success and `<bot> Error: <reason>` failures, consumed by steam-tools through ASF's `/Api/Command` IPC. Existing craft/privacy specs keep receiver-prefixed not-found replies for their own commands; this change must leave those untouched.

## Goals / Non-Goals

**Goals:**

- Make `ADDFRIEND` failure replies unambiguous and follow the target-bot reply contract: requested bot name for unknown/unloaded targets, explicit not-loaded/disabled hint, and `Error:` marker for failure replies.
- Add a Master-only, read-only `FRIENDSTATUS <botName> <steamId>` command over the existing `/Api/Command` IPC path with a stable relationship token contract.
- Keep success replies and send/idempotency behavior of `ADDFRIEND` unchanged.
- Update tests, README, CHANGELOG, and version metadata per repository rules.

**Non-Goals:**

- No automatic acceptance of incoming friend requests and no reverse invite flow; `steam-cards-bot` already auto-accepts incoming invites, and the target bot must be online for either direction.
- No REST controller/endpoint; commands over ASF IPC are the established interface for friend operations.
- No change to `ADDFRIEND`'s fire-and-forget send semantics or `ShouldSkipInvite` rules (`Friend`/`RequestInitiator` short-circuit).
- Do not change the documented not-found reply wording of craft or privacy commands.

## Decisions

### 1. Command-based `FRIENDSTATUS` over existing IPC

Add a Master-only command handled in `OnBotCommand` alongside `ADDFRIEND`, sharing the same `Bot.GetBots` resolution and `Utilities.InParallel` fan-out. Rationale: steam-tools already talks to ASFPlus commands via `/Api/Command`; a new REST controller would add DTOs/routes/auth surface for a single read without benefiting the existing friend workflow. ASF access control (`Master`) stays at the command dispatch layer, matching `ADDFRIEND`.

### 2. Reply contract changes for `ADDFRIEND`

- Keep `<bot> OK` and `<bot> OK (already friends)` unchanged.
- Unknown/unloaded target (`Bot.GetBots` null/empty): reply `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` — prefix uses the requested bot name, not the receiving bot, and includes the not-loaded/disabled hint.
- Target bot not connected: reply `<targetBot> Error: Bot is not connected.` — add the `Error:` marker so failure is detectable by the documented marker, not merely by absence of `OK`.
- Dispatch failure and self-invite already use `<targetBot> Error: <reason>`; unchanged.
- Use a friend-command-specific formatter (for example via existing `FormatError`) rather than changing the shared `FormatBotNotFound` used by craft command call sites, preserving craft/privacy reply specs.

Alternative considered: keep `<requestedBot> Bot not found.` without `Error:`. Rejected because the existing automation contract says failures carry `Error:`, and the extra hint directly explains the disabled/zipped-bot failure mode.

### 3. `FRIENDSTATUS` syntax, parsing, and reply tokens

- Command verb: `FRIENDSTATUS` (case-insensitive, Master-only). Helper `IsFriendStatusCommand(command, access)` parallels `IsAddFriendCommand`.
- Arguments: `<botName> <steamId>`; reuse the same bot-name + positive numeric SteamID validation as `ADDFRIEND` (generalize the parser or call it with verb-specific usage formatting). Usage reply: `<receiver> Usage: FRIENDSTATUS <botName> <steamId>`; no relationship reported.
- Resolution: `Bot.GetBots(botName)`. Null/empty → `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).`.
- Per resolved bot: if `!targetBot.IsConnectedAndLoggedOn` → `<targetBot> Error: Bot is not connected.`. Otherwise read `targetBot.SteamFriends.GetFriendRelationship(steamId)` and map the enum to a stable token: `Friend`, `RequestInitiator`, `RequestRecipient`, `None`, `Blocked`, `Ignored`, `Suggested`; any other/undefined value maps to `Unknown`. Wrap unexpected exceptions as `<targetBot> Error: <reason>` (never crash the command).
- Reply on success: `<targetBot> <RelationshipToken>` exactly one token after `>`, e.g. `<soymongolo693> Friend`. Multi-bot patterns emit one line per bot as `ADDFRIEND` does.
- Read-only: no `AddFriend`/`RemoveFriend` calls.

### 4. Relationship reading model

`SteamFriends.GetFriendRelationship(steamId)` returns SteamKit2's `EFriendRelationship` from the bot's cached friend list state. Because `ADDFRIEND` dispatch is fire-and-forget, an immediate `FRIENDSTATUS` may briefly report `None` or `RequestInitiator` before Steam updates the relationship; steam-tools handles that by polling with retries/timeouts and treating only `Friend` as accepted. The plugin itself stays stateless and does not wait.

### 5. Versioning and documentation

Per `AGENTS.md`, user-facing changes require README updates (`Friend invite` section: updated failure replies and new `FRIENDSTATUS` command) and a CHANGELOG entry. Bump `Directory.Build.props` `Version` from `1.0.0.2` to `1.0.0.3`, add the matching `## [1.0.0.3] - YYYY-MM-DD` CHANGELOG section plus compare link (release tag `v1.0.0.3` must match). Keep all documented examples consistent with the command reply contract.

## Risks / Trade-offs

- **Scripts/muscle memory matching old `<receiver> Bot not found.` or missing-`Error:` connected replies** → success replies are unchanged; only failure wording becomes clearer and gains the documented `Error:` marker. README/spec/tests are updated together.
- **Relationship state lag or stale friend-list cache** → steam-tools polls with bounded retries and treats only `Friend` as accepted; `FRIENDSTATUS` remains a point-in-time read.
- **Multi-bot patterns produce multi-line replies** → same existing fan-out behavior as `ADDFRIEND`; steam-tools queries a single target bot and validates its prefix.
- **Older steam-tools or other clients invoking `FRIENDSTATUS`** → additive command; unknown verb is handled by ASF as before. New steam-tools against old ASFPlus fails verification with the raw reply until ASFPlus is deployed.
- **`GetFriendRelationship` throwing for unexpected input** → per-bot try/catch converts to `<bot> Error: <reason>` without affecting other bots.

## Migration Plan

1. Deploy ASFPlus `1.0.0.3` (additive command and reply wording fixes) before or together with the coordinated steam-tools change `level-up-ensure-friends-online`.
2. No config, database, or REST schema migrations; existing `ADDFRIEND` invocations remain compatible.
3. Rollback is reverting the plugin build; steam-tools then fails `FRIENDSTATUS` verification with the raw reply and should be rolled back if needed.
