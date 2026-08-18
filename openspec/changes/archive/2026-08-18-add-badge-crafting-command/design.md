## Context

See proposal.md - Why. ASFPlus currently implements `IASF, IBot, IBotConnection, IGitHubPluginUpdates, IBotModules, IBotTradeOfferResults` but no command interface, so it cannot respond to chat/IPC commands. The badge-crafting behavior (fetch craftable badges, craft each, 100 XP per badge, level-ups) is proven in ASFEnhance's `Profile` module (`CRAFTBADGE`/`CB`). It relies on parsing the Steam Community `badges/` page HTML and POSTing to `ajaxcraftbadge`.

## Goals / Non-Goals

**Goals:**
- Add command handling to the plugin via `IBotCommand2`.
- Implement the craft-all command `CRAFTBADGE`/`CRAFTBADGES`/`CB` at Master access.
- Fetch craftable badges from Steam Community and craft each one (normal + foil), reporting success count.
- Keep the badge-crafting logic in dedicated modules so the entry point stays thin.
- Add AngleSharp for HTML parsing; add unit tests for the parser and dispatch.
- Remove the live ASFEnhance reference in `Directory.Build.props`.

**Non-Goals:**
- No `CRAFTSPECIFYBADGE` (craft-by-appid) command — craft-all only, per scope decision.
- No changes to bot-management, CS item forwarding, or auto-update behavior.
- No localization framework port; responses use plain strings (project has no resx localization).

## Decisions

- **Add `IBotCommand2` to the entry point.** ASF dispatches unrecognized commands to `OnBotCommand(bot, access, message, args, steamID)`. The plugin already implements several `IPlugin`-derived interfaces; adding `IBotCommand2` gives it a command surface. The handler checks `access >= EAccess.Master` for `CRAFTBADGE`/`CB` (aliases `CRAFTBADGES`), returns `null` for unrecognized commands so other plugins/ASF can handle them.
- **New module split** mirrors the existing thin-entry-point pattern (`plugin-code-organization` spec): a `BadgeCraftingCommand` class owns the command response and parsing of the appid list; a `BadgeCraftingWebRequest` class wraps the Steam Community fetch (`UrlGetToHtmlDocumentWithSession`) and the `ajaxcraftbadge` POST (`UrlPostToJsonObjectWithSession`); a `BadgeCraftingHtmlParser` parses the badges page into `Dictionary<int, int>` (appid → level, negative for foil). The entry point only dispatches.
- **Add `AngleSharp` as a compile-only dependency** (`IncludeAssets="compile"`, matching `SteamKit2`) to parse the badges HTML, consistent with ASFEnhance. Alternative considered: regex-only parsing — rejected as brittle.
- **Serialize crafts with a `SemaphoreSlim` + small delay** between requests to avoid hammering Steam, matching ASFEnhance's throttling. Each craft posts `appid`, `series=1`, `border_color` (foil flag), `levels=1` and checks the response `EResult.OK`.
- **Response strings are plain English literals** (e.g. "No craftable badges found.", "Crafted N/N badges successfully.") rather than a resx localization layer, keeping scope minimal.
- **Remove ASFEnhance reference** by rewording the `Directory.Build.props` CA1724 comment to not name ASFEnhance (e.g. describe the intentional namespace/type-name match generically). Archived change docs are historical and left untouched.

## Risks / Trade-offs

- [Steam Community page/HTML structure changes break parsing] → Mitigation: parser targets stable selectors (`div.badge_row.is_link`, `a.badge_craft_button`, `div.badge_info_description`); unit tests with sample HTML catch regressions.
- [AngleSharp adds a transitive dependency and build surface] → Mitigation: `IncludeAssets="compile"` keeps it out of the plugin output, matching existing ASF-shared deps.
- [Crafting consumes the bot's collectible cards (material cost)] → Mitigation: command is Master-access only and opt-in; docs note that crafting consumes card drops for XP.
- [Throttling makes many badges slow] → Mitigation: serialize with a short delay; acceptable for a manual, opt-in command.
- [Foil badges handled specially] → Mitigation: parser marks foil via negative level; craft posts `border_color=1` for foil.

## Migration Plan

1. Add `AngleSharp` to `ASFPlus.csproj` and add `IBotCommand2` to the entry point.
2. Implement the badge-crafting modules (command, web request, HTML parser).
3. Wire the command dispatch in `OnBotCommand`.
4. Add unit tests (HTML parser on sample pages, dispatch/access handling).
5. Reword the `Directory.Build.props` CA1724 comment to drop ASFEnhance.
6. Update `README.md` and `architecture.md` with the command docs.
7. Build and run tests.
