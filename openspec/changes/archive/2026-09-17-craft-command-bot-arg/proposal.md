## Why

steam-tools' level-up craft step sends `CRAFTBADGES <botName> [count]`, following the repo-wide ASF convention (`redeem <bot> <key>`, `status <bot>`, `ADDFRIEND <bot> <steamId>` — bot name is `args[1]`). But ASFPlus parses the badge count from `args[1]`, so it receives the bot name where it expects a number and replies `<bot> Error: Invalid badge count.` — every level-up craft fails, including count-less invocations.

## What Changes

- `CRAFTBADGE`/`CRAFTBADGES`/`CB` accept a leading bot-name argument: `CRAFTBADGES <botName> [count]`. The count, when present, moves to `args[2]`; when absent, all craftable badges are crafted (existing behavior).
- `ADDFRIEND`-style bot-name validation applies: unknown bot name → `<bot> Bot not found.`-equivalent error, no crafting.
- Bare `CRAFTBADGES [count]` (no bot name, e.g. typed manually in the bot's own chat) keeps working: when `args[1]` parses as a positive integer it is treated as the count.
- Reply contract unchanged (`<bot> Crafted <success>/<total> badge(s) successfully.` / `<bot> Error: <reason>`).

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `badge-crafting`: command syntax gains the leading `<botName>` argument and disambiguation rules.

## Impact

- `ASFPlus/ASFPlus.cs` (`TryParseBadgeCraftCount`, `OnBotCommand` routing), `ASFPlus.Tests/BadgeCraftingCommandTests.cs`.
- steam-tools needs no change (it already sends the bot-name-first form).
- Manual chat usage `CRAFTBADGE 2` keeps working via the numeric-args[1] fallback.
