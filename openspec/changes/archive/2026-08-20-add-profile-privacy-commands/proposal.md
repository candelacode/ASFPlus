## Why

ASF's built-in `PRIVACY` command requires listing all 7 privacy settings in a strict order and enforces child/parent constraints, which is error-prone and clobbers unrelated settings unless every value is restated. The plugin operators want a simple way to make a bot's **game inventory** and **game details** publicly viewable so they can inspect bot inventories on the Steam Community website — e.g. `!SETINVPRIVACY bot1 public`.

## What Changes

- Add a **`SETINVPRIVACY`** command (aliases `INVPRIVACY`) with syntax `!SETINVPRIVACY <botName> <public|private>` that sets the bot's Steam **Inventory** privacy setting only, leaving all other privacy settings untouched.
- Add a **`SETGAMEDETAILSPRIVACY`** command (alias `GAMEDETAILSPRIVACY`) with syntax `!SETGAMEDETAILSPRIVACY <botName> <public|private>` that sets the bot's Steam **Game Details** (owned games) privacy setting only.
- Both commands require **Master** access (mirroring the existing `CRAFTBADGE` command).
- Both commands **auto-raise the parent (Profile) privacy** to the requested level when the child setting cannot be as public as the parent (e.g. setting inventory Public while the profile is Private also sets the profile to Public).
- Invalid values (anything other than `public`/`private`, missing bot name, etc.) produce a usage/error response and change nothing.
- The plugin reads the bot's current privacy settings first and patches only the targeted setting, so no other setting regresses.

## Capabilities

### New Capabilities
- `profile-privacy`: the `SETINVPRIVACY`/`INVPRIVACY` and `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY` commands that set a bot's Inventory and Game Details privacy to Public or Private while preserving all other privacy settings, auto-raising the Profile when the child constraint requires it.

### Modified Capabilities
- *(none)*

## Impact

- **Affected code**: new `ASFPlus/PrivacyCommand.cs` (command entry + parsing), new `ASFPlus/PrivacyWebRequest.cs` (fetch current settings page + POST to `ajaxsetprivacy`), new `ASFPlus/PrivacyHtmlParser.cs` (parse current values from the privacy settings page); `ASFPlus/ASFPlus.cs` `OnBotCommand` gains dispatch for the two new verbs; new tests in `ASFPlus.Tests/PrivacyCommandTests.cs`.
- **APIs/behavior**: two new plugin commands at Master access; additive and backward compatible. Reuses the public `ArchiWebHandler` HTTP helpers already used by badge crafting (`UrlGetToHtmlDocumentWithSession`, `UrlPostToJsonObjectWithSession`). `ChangePrivacySettings`/`UserPrivacy` in ASF stay `internal` and are NOT used — the plugin mirrors the `ajaxsetprivacy` call.
- **Dependencies**: none new. Existing AngleSharp reference reused for HTML parsing.
- **Docs**: `README.md` and `architecture.md` command documentation updated with both commands, their syntax, access level, and behavior.
