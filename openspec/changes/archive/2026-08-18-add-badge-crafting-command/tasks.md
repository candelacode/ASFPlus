## 1. Dependency and command surface

- [x] 1.1 Add `AngleSharp` package to `ASFPlus/ASFPlus.csproj` with `IncludeAssets="compile"` (matching `SteamKit2`).
- [x] 1.2 Add `IBotCommand2` to the entry point's interface list in `ASFPlus/ASFPlus.cs`.
- [x] 1.3 Implement `OnBotCommand(Bot bot, EAccess access, string message, string[] args, ulong steamID)` that returns `null` for unrecognized commands and dispatches `CRAFTBADGE`/`CRAFTBADGES`/`CB` at Master access to the badge-crafting handler.
- [x] 1.4 Verify the project builds after adding the dependency and interface: `dotnet build ASFPlus.slnx -c Release`.

## 2. Badge-crafting modules

- [x] 2.1 Create `BadgeCraftingHtmlParser.cs` in namespace `ASFPlus` that parses the Steam Community badges page into a `Dictionary<int, int>` of appid → level (negative level for foil badges), using `AngleSharp` selectors `div.badge_row.is_link`, `a.badge_craft_button`, and `div.badge_info_description>div:nth-child(2)`, and appid/level extraction via the `gamecards/(\d+)` and level regexes.
- [x] 2.2 Create `BadgeCraftingWebRequest.cs` in namespace `ASFPlus` that: (a) fetches the bot's craftable badges via `bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(.../badges/)` and parses with the HTML parser; (b) crafts a single badge via `bot.ArchiWebHandler.UrlPostToJsonObjectWithSession(.../ajaxcraftbadge/)` posting `appid`, `series=1`, `border_color` (foil flag), `levels=1`, returning success when the response `EResult` is `OK`.
- [x] 2.3 Create `BadgeCraftingCommand.cs` in namespace `ASFPlus` with a `ResponseCraftBadge(Bot bot)` method that: checks the bot is connected and logged on; fetches craftable badges; returns "not connected" / network error / "no craftable badges" responses as appropriate; crafts each badge serially with a `SemaphoreSlim` and small delay; returns the success/total count.
- [x] 2.4 Wire the new modules into the entry point so the `CRAFTBADGE` command calls `BadgeCraftingCommand.ResponseCraftBadge(bot)`.
- [x] 2.5 Build and confirm no analyzer errors: `dotnet build ASFPlus.slnx -c Release`.

## 3. Unit tests

- [x] 3.1 Add `BadgeCraftingHtmlParserTests.cs` to `ASFPlus.Tests/` covering: parsing a page with one craftable normal badge; parsing a page with a craftable foil badge (negative level); parsing a page with a badge that has no craft button (excluded); empty/no-craftable page returns empty; null document returns null.
- [x] 3.2 Add `BadgeCraftingCommandTests.cs` to `ASFPlus.Tests/` covering the response behavior for: bot not connected; no craftable badges; network failure on fetch; and (where the parser/command are separable) the success/total reporting.
- [x] 3.3 Add an access-handling test asserting the `CRAFTBADGE`/`CB` dispatch requires Master access and unrecognized commands return `null`.
- [x] 3.4 Run `dotnet test ASFPlus.slnx -c Release` and ensure all tests pass.

## 4. Remove ASFEnhance reference

- [x] 4.1 Reword the `Directory.Build.props` CA1724 suppression comment so it no longer names ASFEnhance (describe the intentional namespace/type-name match generically instead).

## 5. Documentation

- [x] 5.1 Update `README.md`: document the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command (Master access, crafts all craftable badges, 100 XP each, can level up the profile, consumes card drops).
- [x] 5.2 Update `architecture.md`: document the badge-crafting module boundaries (`BadgeCraftingCommand`, `BadgeCraftingWebRequest`, `BadgeCraftingHtmlParser`), the new `IBotCommand2` command surface, and the AngleSharp dependency.
- [x] 5.3 Verify no `ASFEnhance` reference remains in the live codebase (excluding `openspec/changes/archive/`): grep `ASFEnhance` across tracked files.

## 6. Final verification

- [x] 6.1 Run `dotnet build ASFPlus.slnx -c Release` and `dotnet test ASFPlus.slnx -c Release`; confirm all pass.
- [x] 6.2 Confirm `ArchiSteamFarm` submodule is unchanged (gitlink only) and no submodule files are staged.
