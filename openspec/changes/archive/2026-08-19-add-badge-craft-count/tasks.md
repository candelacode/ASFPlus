## 1. Command count parsing and dispatch

- [x] 1.1 Add an optional `int? count = null` parameter to `BadgeCraftingCommand.ResponseCraftBadge(Bot bot)` in `ASFPlus/BadgeCraftingCommand.cs`.
- [x] 1.2 In `ResponseCraftBadge`, when `count` is provided, cap the craftable badge list to the first `count` entries (e.g. `craftableAppIds.Take(count)`) before the craft loop, and use the capped count as the reported total.
- [x] 1.3 In `ASFPlus/ASFPlus.cs` `OnBotCommand`, parse `args[1]` (when present) with `int.TryParse`; pass the parsed count to `ResponseCraftBadge`. When a count argument is present but not a positive integer (non-numeric, zero, or negative), return an error/usage response and craft nothing.
- [x] 1.4 Verify no-argument behavior is unchanged: `CRAFTBADGE`/`CRAFTBADGES`/`CB` with no extra arguments still crafts every craftable badge.

## 2. Unit tests

- [x] 2.1 Add tests to `ASFPlus.Tests/BadgeCraftingCommandTests.cs` (or a new focused test class) covering: `args` with a valid count passes the parsed count to the handler; an absent count passes `null`; non-numeric, zero, and negative counts produce the usage response; count greater than available badges caps at the total.
- [x] 2.2 Add a test asserting the success/total reporting uses the capped count (e.g. 3 available, count 2, format result reports `/2`).
- [x] 2.3 Run `dotnet test ASFPlus.slnx -c Release` and ensure all tests pass.

## 3. Documentation

- [x] 3.1 Update `README.md` badge-crafting command docs: document the optional count argument (e.g. `CRAFTBADGE 2` crafts at most 2 badges; no argument crafts all; invalid counts are rejected).
- [x] 3.2 Update `architecture.md` badge-crafting section: note the count argument handling in the command dispatch and craft loop.

## 4. Final verification

- [x] 4.1 Run `dotnet build ASFPlus.slnx -c Release` and `dotnet test ASFPlus.slnx -c Release`; confirm all pass.
- [x] 4.2 Confirm `ArchiSteamFarm` submodule is unchanged (gitlink only) and no submodule files are staged.