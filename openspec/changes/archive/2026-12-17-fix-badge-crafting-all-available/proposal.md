# Proposal

## Why

`CRAFTBADGES` currently reports `Crafted 0/4` even when Steam confirms four badges, because it reads the wrong response field, and it only attempts one craft per game, so multiple sets of the same game are never consumed. A level-up that sends 13 sets across 4 games stays at level 27 instead of reaching 30, and the caller cannot trust the reported crafted count.

## What Changes

- Read the Steam `ajaxcraftbadge` response `success` EResult and count a craft as successful only when Steam confirms it.
- Preserve each craftable badge variant (game + normal/foil + current level) instead of collapsing entries by app id.
- Craft up to the requested count across repeated badge levels of the same game (normal badges up to level 5, foil badge once), continuing with other badges when one fails; with no count, craft everything currently craftable.
- Return an accurate `Crafted <success>/<total> badge(s) successfully.` reply whose success count reflects confirmed Steam crafts; the count cap limits successful crafts across games rather than distinct games.
- Add tests for response parsing and multi-craft selection/looping, and document the behavior in the badge-crafting spec and architecture notes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `badge-crafting`: All craftable badges (including repeated levels of one game) are crafted, the count limit applies to confirmed crafts, and the reported success count matches Steam's confirmation.

## Impact

Affected code: `ASFPlus/BadgeCraftingCommand.cs`, `ASFPlus/BadgeCraftingWebRequest.cs`, `ASFPlus/BadgeCraftingHtmlParser.cs`, `ASFPlus.Tests/BadgeCrafting*Tests.cs`, `architecture.md`, `README.md`. Command syntax stays unchanged; existing callers still parse `Crafted <success>/<total>`.
