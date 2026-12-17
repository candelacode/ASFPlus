# Tasks

## 1. ADDFRIEND failure reply contract

- [x] 1.1 Update `ASFPlus/FriendInviteCommand.cs`: when `Bot.GetBots(botName)` returns no bots, reply `<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).` using the requested bot name instead of the receiving bot; change the not-connected reply to `<targetBot> Error: Bot is not connected.`; keep `<bot> OK` / `<bot> OK (already friends)` and craft/privacy not-found wording unchanged. Verify with updated/new `ASFPlus.Tests/FriendInviteCommandTests.cs` assertions for requested-name prefix and `Error:` markers, running the focused tests.
- [x] 1.2 Check any call sites/tests covering `FriendInviteCommand.FormatBotNotFound` or `FormatNotConnected` (including `ASFPlus/ASFPlus.cs` craft unknown-bot branch) still match their documented receiver-prefixed contracts; verify with `dotnet test ASFPlus.Tests` and no unintended reply-text changes outside friend commands.

## 2. FRIENDSTATUS command

- [x] 2.1 Add `FRIENDSTATUS <botName> <steamId>` handler and Master-only access check: reuse the `<botName> <steamId>` parser/validation with verb-specific usage `<receiver> Usage: FRIENDSTATUS <botName> <steamId>`, resolve with `Bot.GetBots`, fan out per bot via `Utilities.InParallel`, return `<botName> Error: Bot not found (not loaded in ASF; it may be disabled).` for unknown/unloaded targets, `<botName> Error: Bot is not connected.` for offline bots, and otherwise `<botName> <RelationshipToken>` mapping `SteamFriends.GetFriendRelationship` to `Friend`/`RequestInitiator`/`RequestRecipient`/`None`/`Blocked`/`Ignored`/`Suggested`/`Unknown` with unexpected exceptions as `<botName> Error: <reason>`; wire dispatch in `ASFPlus/ASFPlus.cs`; verify with unit tests for `IsFriendStatusCommand` access and parsing.
- [x] 2.2 Add unit tests covering every relationship token mapping, pending outgoing invite, not-connected error, unknown target using requested name, malformed/zero/non-numeric arguments usage reply, authorization denied, and read-only behavior (no `AddFriend`/`RemoveFriend` calls); verify with `dotnet test ASFPlus.Tests`.

## 3. Documentation, version, and changelog

- [x] 3.1 Update `README.md` Friend invite section for the new `ADDFRIEND` failure replies and the `FRIENDSTATUS` command (syntax, Master access, reply tokens, failure replies), and update `architecture.md` command-surface notes as needed; verify documented examples match formatter constants and tests.
- [x] 3.2 Bump `Directory.Build.props` `Version` to `1.0.0.3` and add matching `CHANGELOG.md` `## [1.0.0.3] - <implementation date>` section with Added/Changed/Fixed entries and compare link per `AGENTS.md`; verify version, changelog heading, and compare-link version match (`1.0.0.3` / `v1.0.0.3`).

## 4. Integration verification

- [x] 4.1 Run `dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo`, `dotnet test ASFPlus.Tests -c Release --no-build --nologo`, and `openspec validate "friend-invite-status-and-reply" --strict`; confirm all pass cleanly.

## Workflow follow-up

- Archive the change after review; publish release `v1.0.0.3` with the `1.0.0.3` changelog section as the release body before deploying the coordinated steam-tools change `level-up-ensure-friends-online`.
