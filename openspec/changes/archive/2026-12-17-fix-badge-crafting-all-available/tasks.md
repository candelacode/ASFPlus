# Tasks

## 1. Fix Steam craft confirmation

- [x] 1.1 Update the `ajaxcraftbadge` response model in `BadgeCraftingWebRequest` to read the `success` EResult (keeping legacy `result` fallback) and return true only for `EResult.OK`; verify with tests covering `{"success":1}` success, non-OK failure, and missing fields.
- [x] 1.2 Change `BadgeCraftingHtmlParser` to return distinct craft targets (appId, foil, level) keyed by appId+foil instead of an appId-keyed dictionary; extend `BadgeCraftingHtmlParserTests` for same-game normal+foil rows, foil level parsing, and existing cases.

## 2. Craft repeated levels across games

- [x] 2.1 Implement the round-robin craft loop in `BadgeCraftingCommand` with per-target capacity (normal `5 - level`, foil `1`), per-target exhaustion after a rejected craft, and the count cap applied to confirmed successes; add unit tests with an injected craft delegate covering 13 needed across 4 games, multiple sets of one game, count-limited crafts, and omitted count.
- [x] 2.2 Report `Crafted <success>/<total>` from confirmed crafts and attempted operations, continuing after individual failures; update `BadgeCraftingCommandTests` and add tests for all-failed (`0/N`), mixed partial success, and count spanning repeated game levels.
- [x] 2.3 Update `architecture.md` and `README.md` badge-crafting documentation for repeated crafts, distinct normal/foil targets, and confirmed success counts; verify docs match the new behavior and `CRAFTBADGES` examples remain accurate.

## 3. Verification

- [x] 3.1 Run `dotnet test ASFPlus.Tests/ASFPlus.Tests.csproj` and confirm all badge-crafting tests pass without regressions in command parsing tests.
- [x] 3.2 Run `openspec validate "fix-badge-crafting-all-available" --strict` and confirm the change validates cleanly.

## Workflow follow-up

- Archive the change after verification and release/deploy the updated plugin to the ASF instance.
