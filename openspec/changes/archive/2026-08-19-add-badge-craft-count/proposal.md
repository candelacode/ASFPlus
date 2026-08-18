## Why

The `CRAFTBADGE`/`CRAFTBADGES`/`CB` command currently crafts every craftable badge the bot has. Users sometimes only want a specific number of badges crafted (e.g. to reach the next profile level without consuming all remaining card drops), and today there is no way to limit the craft.

## What Changes

- **Add an optional count argument** to the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command, e.g. `CB 2` crafts at most 2 craftable badges.
- **No argument** keeps the existing behavior: craft all craftable badges.
- **Count larger than available** crafts only the badges available (cap at the total).
- **Invalid count** (non-numeric, zero, or negative) produces an error/usage response and no badges are crafted.
- **Access and aliases unchanged**: still Master access, still `CRAFTBADGE`/`CRAFTBADGES`/`CB`.

## Capabilities

### New Capabilities
- *(none)*

### Modified Capabilities
- `badge-crafting`: the `CRAFTBADGE`/`CB` command gains an optional count parameter that limits how many craftable badges are crafted; the no-argument form keeps crafting all.

## Impact

- **Affected code**: `ASFPlus/ASFPlus.cs` (`OnBotCommand` argument parsing), `ASFPlus/BadgeCraftingCommand.cs` (craft limit logic and result reporting), and tests in `ASFPlus.Tests/BadgeCraftingCommandTests.cs` (argument parsing and count handling).
- **APIs/behavior**: `CRAFTBADGE`/`CB [count]` at Master access; new optional parameter is additive and backward compatible.
- **Dependencies**: none.
- **Docs**: `README.md` and `architecture.md` command documentation updated with the optional count parameter.