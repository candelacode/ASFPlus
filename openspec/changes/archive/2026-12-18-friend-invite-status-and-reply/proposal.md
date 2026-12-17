# Proposal

## Why

When `ADDFRIEND <botName> <steamId>` targets a bot that is not loaded in ASF (for example, disabled and zipped), ASFPlus replies with the receiving bot's name (`<jkarloscan> Bot not found.`), so automation sees a wrong-bot reply instead of the actual missing or disabled target. There is also no read-only way for automation to confirm that a pending friend invite was accepted before relying on the friendship for a trade.

## What Changes

- Make `ADDFRIEND` failure replies follow the target-bot reply contract: an unknown or unloaded target bot is reported with the requested bot's name and an explicit error saying it is not loaded in ASF and may be disabled; a target bot that is not connected is reported as an error too. Success replies (`<bot> OK`, `<bot> OK (already friends)`) stay unchanged.
- Add a Master-only, read-only `FRIENDSTATUS <botName> <steamId>` command that resolves the target bot and returns its current Steam friend relationship as a stable token (`<botName> <Relationship>`, for example `<botName> Friend`, `RequestInitiator`, `RequestRecipient`, `None`, `Blocked`, `Ignored`, `Suggested`, or `Unknown`), with `<botName> Error: <reason>` on failure.
- Update the `friend-invite` spec, README, CHANGELOG, version metadata, and tests. No automatic friend-request acceptance or reverse invite flow is added: steam-cards-bot already accepts incoming invites, and the target bot must still be online for either direction.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `friend-invite`: Clarifies the automation reply contract for `ADDFRIEND` failures and adds the `FRIENDSTATUS` relationship query command.

## Impact

Affected code: `ASFPlus/FriendInviteCommand.cs` (or a small friend-status helper/command handler), `ASFPlus/ASFPlus.cs` command dispatch/access check, `ASFPlus.Tests/FriendInviteCommandTests.cs`, README, CHANGELOG, and `Directory.Build.props`. Steam-tools consumes `FRIENDSTATUS` through the existing `/Api/Command` IPC path in the coordinated `steam-tools` change `level-up-ensure-friends-online`. No REST route or config-file format change.
