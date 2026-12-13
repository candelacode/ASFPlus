## Context

See proposal.md - Why. The `CRAFTBADGE`/`CRAFTBADGES`/`CB` command currently crafts every craftable badge with no arguments. Dispatch happens in `ASFPlus.cs` (`OnBotCommand`, `IsBadgeCraftCommand`), and the craft loop lives in `BadgeCraftingCommand.ResponseCraftBadge`. ASF passes command arguments to `OnBotCommand` via the `args` array (`args[0]` is the command verb), so an optional count arrives as `args[1]`.

## Goals / Non-Goals

**Goals:**
- Accept an optional positive-integer count on the existing command without breaking the no-argument behavior.
- Keep the craft loop and web-request logic untouched; only the dispatch and the loop bound change.
- Report accurate success/total counts when a count caps the crafts.

**Non-Goals:**
- No new command verbs, no craft-by-appid, no changes to access levels, throttling, or fetch/craft mechanics.
- No changes to the HTML parser or web request modules.

## Decisions

- **Parse the count in `OnBotCommand` and pass it to the command handler.** `IsBadgeCraftCommand` stays responsible only for verb + access gating. A new `int` parameter (e.g. `ResponseCraftBadge(Bot bot, int? count = null)`) carries the optional count. Rationale: keeps the existing `IsBadgeCraftCommand` signature/tests intact; parsing is a one-liner. Alternative considered: parsing inside `BadgeCraftingCommand` — rejected because dispatch already receives `args` and validates the verb.
- **Validate the count before crafting.** `args[1]` is parsed with `int.TryParse` (invariant). A non-numeric value, zero, or negative count produces a usage-style response (e.g. "Invalid badge count.") and crafts nothing. Rationale: clear, predictable failure instead of silently crafting all. Alternatives: ignoring invalid values (rejected — hides user error), clamping to 1 (rejected — surprising).
- **Cap the craft loop to the minimum of count and available badges.** In `ResponseCraftBadge`, `Take(count)` on the craftable badge list before iterating. The success/total report uses the actual attempted count so the response stays truthful. Rationale: reuses the existing serialized loop and delay; no changes to `BadgeCraftingWebRequest`. Alternative considered: early-exit loop with a `remaining` counter — equivalent behavior, rejected as noisier.
- **Docstring/usage format unchanged.** The response string format stays `"Crafted {success}/{total} badge(s) successfully."`; `total` reflects the capped count.

## Risks / Trade-offs

- [Count is interpreted as an index into a stable-order list; Steam's badges page ordering could change] → Mitigation: order is not semantic for the user (any N badges is acceptable), and the count only selects a prefix of the fetched list.
- [Users may pass a huge count expecting all badges when there are more than they think] → Mitigation: count is capped at the available total; response reports the actual number attempted.
- [Non-numeric/negative counts now produce an error where before they were ignored as unknown commands] → Mitigation: deliberate and documented; the response is explicit so users can correct the input.

## Migration Plan

1. Add the optional count parameter to `BadgeCraftingCommand.ResponseCraftBadge` and cap the loop with `Take(count)`.
2. Parse `args[1]` in `OnBotCommand` (via `int.TryParse`) and pass the validated count; respond with a usage message on invalid input.
3. Add/adjust unit tests for argument parsing and count behavior (no count, count cap, count over total, invalid count).
4. Update `README.md` and `architecture.md` command docs with the optional parameter.
5. Build and run tests.