## Context

See proposal.md - Why. The plugin dispatches bot commands in `ASFPlus.OnBotCommand` (`ASFPlus/ASFPlus.cs:108`), gating each verb + access with a helper such as `IsBadgeCraftCommand` and delegating to a dedicated static command class (e.g. `BadgeCraftingCommand`). ASF's own `PRIVACY` command (`ArchiSteamFarm/.../Commands.cs:2427`) requires all 7 privacy values in a fixed order and enforces child/parent constraints, so it cannot set only the Inventory or Game Details without restating every value.

Steam stores these on the web: the current values are on `https://steamcommunity.com/<profile>/edit/settings`, and changes are POSTed to `<profile>/ajaxsetprivacy` with form fields `eCommentPermission` (byte) and `Privacy` (JSON of the six settings: `PrivacyProfile`, `PrivacyOwnedGames`, `PrivacyPlaytime`, `PrivacyFriendsList`, `PrivacyInventory`, `PrivacyInventoryGifts`) — see ASF's `ArchiWebHandler.ChangePrivacySettings` (`ArchiSteamFarm/.../ArchiWebHandler.cs:1608`). That method and `UserPrivacy` are `internal` and `ArchiSteamFarm` has no `InternalsVisibleTo` for `ASFPlus`, so the plugin must mirror the HTTP call itself. The public `ArchiWebHandler` helpers the badge-crafting code already uses (`UrlGetToHtmlDocumentWithSession`, `UrlPostToJsonObjectWithSession`, `GetAbsoluteProfileURL`) are sufficient to do so.

## Goals / Non-Goals

**Goals:**
- Two simple commands that change exactly one privacy setting (`Inventory` or `Game Details`) to `public`/`private` for a named bot, preserving every other setting.
- Auto-raise the parent `Profile` setting when the requested child value would otherwise violate Steam's child/parent constraint.
- Reuse the existing badge-crafting code organization (thin entry point + dedicated static classes) and public `ArchiWebHandler` HTTP helpers.

**Non-Goals:**
- No support for `friends`/`FriendsOnly` values (only `public`/`private` per the request).
- No changes to comment permission, playtime, friends list, or inventory gifts settings.
- No modification of ASF internals; the plugin does not add `InternalsVisibleTo` or call `ChangePrivacySettings`/`UserPrivacy`.
- No REST/IPC surface — this is a chat/IPC command only, like `CRAFTBADGE`.

## Decisions

- **Two dedicated commands instead of reusing ASF's `PRIVACY`.** `SETINVPRIVACY` (alias `INVPRIVACY`) targets `PrivacyInventory`; `SETGAMEDETAILSPRIVACY` (alias `GAMEDETAILSPRIVACY`) targets `PrivacyOwnedGames`. Rationale: a focused command cannot clobber the other six settings, which `PRIVACY` risks unless every value is restated. Alternative considered: a single command with a `inventory|gamedetails` selector — rejected because the user explicitly asked for two independent commands.
- **Dispatch in `OnBotCommand` with verb helpers, Master access.** Add `IsSetInventoryPrivacyCommand(command, access)` and `IsSetGameDetailsPrivacyCommand(command, access)` (case-insensitive verbs, `access >= EAccess.Master`), mirroring `IsBadgeCraftCommand`. `args[1]` is the target bot name, `args[2]` is the value; missing/invalid parts produce a usage response. The receiving bot is not necessarily the target — the plugin resolves the named target via `Bot.GetBots(args[1])` (the same lookup ASF's `ResponsePrivacy` uses) and acts on it. Rationale: ASF passes the full argument list to plugin `OnBotCommand` (it does not strip bot names for plugins), and the user's requested syntax is `!<cmd> <botName> <public|private>`.
- **Read-then-patch to preserve other settings.** Because `UserPrivacy`/`ChangePrivacySettings` are internal, the plugin GETs `<profile>/edit/settings` via `UrlGetToHtmlDocumentWithSession`, parses the currently selected value of each setting with a dedicated `PrivacyHtmlParser` (AngleSharp, as used for badges), overrides only the target setting, auto-raises `Profile` when needed, and POSTs the full payload. Rationale: the only way to change one setting without resetting the others, since Steam's endpoint takes the full set. Alternative considered: hardcoding defaults — rejected because it would silently reset unrelated settings.
- **Auto-raise the parent profile.** Steam requires a child setting to be no more public than its parent; `ECommunityPrivacy` orders `Private < FriendsOnly < Public`. When the requested value is more public than the current `Profile`, set `Profile` to the requested value as well. Rationale: matches the user's decision ("auto-raise profile too") and makes the command succeed in one call. When the requested value is equal or more private than the profile, the profile is left untouched.
- **Mirror the `ajaxsetprivacy` POST payload exactly.** POST `<profile>/ajaxsetprivacy` with `eCommentPermission` (byte, unchanged from current) and `Privacy` as JSON using the same six property names ASF uses, via `UrlPostToJsonObjectWithSession<T>`; success when the response `EResult` is `OK`. Rationale: this is the exact wire format Steam's UI and ASF use.
- **Module layout follows the existing trio pattern.** `PrivacyCommand` (entry/parsing/result formatting), `PrivacyWebRequest` (HTTP: fetch settings page, POST change), `PrivacyHtmlParser` (pure parser of current values). Rationale: matches `BadgeCraftingCommand`/`BadgeCraftingWebRequest`/`BadgeCraftingHtmlParser` and the `plugin-code-organization` spec.

## Risks / Trade-offs

- [Steam changes the HTML of the `/edit/settings` page, breaking the parser] → Mitigation: parser is pure and isolated; if any required field is missing it returns a "could not read current settings" error and changes nothing, so a broken parse never resets settings. Exact selectors are confirmed during implementation.
- [The `Privacy` JSON property names drift from what Steam's endpoint expects] → Mitigation: they mirror ASF's `UserPrivacy.PrivacySettings` `[JsonPropertyName]` values, which ASF ships against current Steam; a non-`OK` response reports failure without partial changes.
- [Auto-raise makes a bot's profile public when the user only asked for inventory/game details] → Mitigation: this is the requested behavior (Steam forbids the child being more public than the parent); it is documented in README so operators understand the profile may be raised.
- [The named target bot may not be the bot that received the command (proxying)] → Mitigation: the plugin resolves `Bot.GetBots(args[1])` and reports per-target results; if the bot is not found, respond with a bot-not-found/usage message.
- [Steam rate limiting on consecutive web calls] → Mitigation: reuse `ArchiWebHandler` session-aware helpers, which already respect ASF's web limiter.

## Migration Plan

1. Add the two verb helpers and dispatch to `ASFPlus.OnBotCommand`.
2. Add `PrivacyCommand`, `PrivacyWebRequest`, `PrivacyHtmlParser` (read current settings → patch → POST).
3. Add unit tests for verb/access gating, argument parsing, value mapping, auto-raise logic, and result formatting.
4. Update `README.md` and `architecture.md` command docs.
5. Build and run the test suite.

## Open Questions

- Exact HTML element names/selectors on the Steam `/edit/settings` page for each of the six settings and comment permission — confirmed during implementation by inspecting the live page; the parser design (fail-closed) does not depend on the specific selectors.
