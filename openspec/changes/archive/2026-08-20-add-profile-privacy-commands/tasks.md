## 1. Command dispatch and argument parsing

- [x] 1.1 Add `IsSetInventoryPrivacyCommand(string command, EAccess access)` and `IsSetGameDetailsPrivacyCommand(string command, EAccess access)` helpers in `ASFPlus/ASFPlus.cs` (case-insensitive verbs `SETINVPRIVACY`/`INVPRIVACY` and `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY`, gated at `access >= EAccess.Master`), mirroring `IsBadgeCraftCommand`.
- [x] 1.2 In `OnBotCommand`, dispatch the two new verbs to `PrivacyCommand.ResponseSetInventoryPrivacy(...)` / `PrivacyCommand.ResponseSetGameDetailsPrivacy(...)`; return `null` for unrecognized commands so ASF/other plugins can handle them.
- [x] 1.3 Implement argument parsing in `PrivacyCommand`: `args[1]` is the target bot name, `args[2]` is the value (`public` or `private`, case-insensitive). Missing bot name, missing/invalid value, or an unknown target bot yields a usage/error response and changes nothing.

## 2. Privacy settings read/patch/apply

- [x] 2.1 Add `PrivacyWebRequest.FetchCurrentSettings(Bot bot)` that GETs `<profile>/edit/settings` via `bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession` (using `GetAbsoluteProfileURL`), returning the parsed current values (six settings + comment permission) or `null` on failure.
- [x] 2.2 Add `PrivacyHtmlParser` that parses the settings page into the currently selected value for `PrivacyProfile`, `PrivacyOwnedGames`, `PrivacyPlaytime`, `PrivacyFriendsList`, `PrivacyInventory`, `PrivacyInventoryGifts`, and `eCommentPermission`; return `null` (fail-closed) when any required field is missing. Confirm the concrete element names/selectors from the live page during implementation.
- [x] 2.3 In `PrivacyCommand`, compute the updated payload: override only the targeted setting (`PrivacyInventory` or `PrivacyOwnedGames`), keep all others, and auto-raise `PrivacyProfile` to the requested value when it is currently less public (using `ECommunityPrivacy` ordering `Private < FriendsOnly < Public`).
- [x] 2.4 Add `PrivacyWebRequest.ChangePrivacySettings(Bot bot, ...)` that POSTs to `<profile>/ajaxsetprivacy` via `UrlPostToJsonObjectWithSession<T>` with form data `eCommentPermission` (byte) and `Privacy` (JSON of the six settings using ASF's exact property names), returning success when the response `EResult` is `OK`.

## 3. Command flow and result reporting

- [x] 3.1 In `PrivacyCommand`, resolve the target bot(s) with `Bot.GetBots(botName)` and run the read-patch-apply flow per target; respond "not connected" when the target is not connected and logged on, without making any web calls.
- [x] 3.2 Format responses per the spec: success (`<botName> ...`), failure on non-OK POST or network error, and error when current settings cannot be read.

## 4. Unit tests

- [x] 4.1 Add `ASFPlus.Tests/PrivacyCommandTests.cs` covering verb + access gating for both commands (valid/invalid verbs, Master vs lower access), value parsing (`public`/`private` case-insensitive, invalid values), and missing bot name.
- [x] 4.2 Add tests for the auto-raise logic (requested public while profile private raises profile; requested private while profile public leaves profile unchanged) and for read-failure producing an error with no change.
- [x] 4.3 Add tests for `PrivacyHtmlParser` using representative settings-page HTML fixtures (all fields present; a missing field yields `null`).

## 5. Documentation

- [x] 5.1 Update `README.md` with both commands: syntax, aliases, access level, accepted values, auto-raise behavior, and example responses.
- [x] 5.2 Update `architecture.md` with the new module layout and the read-patch-apply flow.

## 6. Final verification

- [x] 6.1 Run `dotnet build ASFPlus.slnx -c Release` and `dotnet test ASFPlus.slnx -c Release`; confirm all pass.
- [x] 6.2 Confirm the `ArchiSteamFarm` submodule is unchanged (gitlink only) and no submodule files are staged.
