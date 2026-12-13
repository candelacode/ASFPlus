## Why

The plugin currently supports bot management and CS item forwarding but exposes no chat/IPC commands. Users want a way to tell a bot to craft any Steam badges it is able to craft; each badge crafted grants 100 XP, which can level up the account's Steam profile. The badge-crafting logic exists in ASFEnhance (`CRAFTBADGE`/`CB`), and this change ports it into ASFPlus as a native command.

## What Changes

- **Add an `IBotCommand2` command handler** to the plugin so it can respond to commands sent to a bot via Steam chat or IPC.
- **Implement the badge-crafting command** `CRAFTBADGE`/`CRAFTBADGES`/`CB` (Master access): fetches the bot's craftable badges from the Steam Community badges page, crafts each one (normal and foil where available), and reports how many succeeded.
- **Add the `AngleSharp` dependency** (`IncludeAssets="compile"`) to parse the Steam Community badges HTML, matching ASFEnhance's approach.
- **Add unit tests** for the badge-crafting HTML parsing and command dispatch logic where feasible.
- **Update docs**: document the new command in `README.md` and `architecture.md` (command syntax, access level, and the 100 XP / level-up behavior).
- **Remove ASFEnhance references** from the project: reword the `Directory.Build.props` CA1724 comment that names ASFEnhance so no reference remains in the live codebase (historical archived change docs under `openspec/changes/archive/` are left as-is).

## Capabilities

### New Capabilities
- `badge-crafting`: the `CRAFTBADGE`/`CB` command that enumerates and crafts a bot's craftable Steam badges (granting 100 XP each and enabling profile level-ups), including its access requirements, the fetch/craft behavior, and the success/failure reporting.

### Modified Capabilities
- *(none — no existing spec-level behavior changes; the new command is a standalone capability and removing the ASFEnhance comment is a code/docs-only cleanup)*

## Impact

- **Affected code**: `ASFPlus/ASFPlus.cs` (add `IBotCommand2`), new badge-crafting modules (e.g. `BadgeCrafting.cs`, `BadgeCraftingWebRequest.cs`, `BadgeCraftingHtmlParser.cs`, `BadgeCraftingCommand.cs`), `ASFPlus/ASFPlus.csproj` (add `AngleSharp`), `Directory.Build.props` (reword CA1724 comment), and the test project (`ASFPlus.Tests/`).
- **APIs/behavior**: new `CRAFTBADGE`/`CB` command at Master access; no changes to existing bot-management or CS item behaviors.
- **Dependencies**: new `AngleSharp` package (compile-only).
- **Docs**: `README.md`, `architecture.md`.
