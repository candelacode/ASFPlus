# Design: craft-command-bot-arg (ASFPlus)

## Context

`OnBotCommand` receives the full split args; `args[0]` is the command. Every other bot-targeting command in this plugin (`ADDFRIEND`) and in ASF itself (`redeem`, `status`) takes the target bot name at `args[1]`. steam-tools already sends `CRAFTBADGES <botName> [count]`; today `TryParseBadgeCraftCount` reads `args[1]` as the count, so the bot name fails integer parsing and every level-up craft errors out.

## Decisions

1. **Disambiguate on shape, keep both forms**: if `args[1]` parses as a positive integer → bare-count form for the receiving `bot` (existing behavior, manual chat use). Otherwise `args[1]` is a bot name → resolve via `Bot.GetBots(botName)` (same resolution as `ADDFRIEND`); unknown → `<receiverBot> Bot not found.`; count optionally parsed from `args[2]` (absent = all; present-but-invalid = `Invalid badge count.` error).
2. **Craft against the resolved bot**, not the receiver; reply prefix uses the resolved bot's name so steam-tools' wrong-bot detection keeps working.
3. **No reply-format change**: success stays `<bot> Crafted <success>/<total> badge(s) successfully.`, failures stay `<bot> Error: <reason>`.

## Edge cases

- `CRAFTBADGES bot1` (no count) → crafts all of bot1 (today: error — this is the core fix).
- `CRAFTBADGES bot1 2` → at most 2 of bot1 (today: error).
- `CRAFTBADGE 2` in own chat → unchanged behavior.
- Named bot not connected → `<namedBot> Error: Bot is not connected.` (existing `ResponseCraftBadge` guard, now with the right name).
- Multi-bot name patterns resolve per `Bot.GetBots` semantics, mirroring `ADDFRIEND`.

## Test strategy

Extend `BadgeCraftingCommandTests`: bot-name-first with/without count, invalid count in both positions, unknown bot name, bare-count regression. Follow existing xUnit-style tests in that project.
