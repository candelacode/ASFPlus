# Tasks: craft-command-bot-arg (ASFPlus)

- [x] 1. Rework craft arg parsing in `ASFPlus.cs` (`TryParseBadgeCraftCount` + `OnBotCommand`): numeric `args[1]` = bare count for receiving bot; otherwise `args[1]` = bot name resolved via `Bot.GetBots`, count from `args[2]`; unknown name → not-found reply; craft against resolved bot with its name in replies.
- [x] 2. Extend `BadgeCraftingCommandTests`: bot-name-first with/without count, invalid count in both positions, unknown bot name, bare-count regression, not-connected named bot.
- [x] 3. Run the ASFPlus test suite; fix all warnings.
- [x] 4. Run `openspec validate` for this change and fix findings.
- [ ] 5. End-to-end check with steam-tools: `CRAFTBADGES <bot> [count]` via ASF API returns `Crafted <s>/<t>` (manual smoke test by user, agents must not `dotnet run`).
