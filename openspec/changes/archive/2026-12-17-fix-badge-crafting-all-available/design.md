# Design

## Context

See `proposal.md - Why`. `BadgeCraftingWebRequest.CraftBadge` deserializes `ajaxcraftbadge` into a `Result` property, while Steam returns `{"success": 1, ...}` with the `EResult`; every craft is therefore reported as failed. `BadgeCraftingHtmlParser` returns a `Dictionary<int,int>` keyed by appId, and `BadgeCraftingCommand` calls `CraftBadge` once per dictionary entry, so multiple sets for one game only produce one craft attempt.

## Goals / Non-Goals

**Goals:**
- Confirmed Steam crafts are counted accurately in the `Crafted <success>/<total>` reply.
- Repeated levels of the same game are crafted up to the requested count or available sets/levels.
- Normal and foil badges for the same game do not collide.

**Non-Goals:**
- Changing command names, bot-name routing, or access checks.
- Adding a card-inventory query API to ASFPlus; badge availability stays driven by the Steam badges page and craft responses.
- Changing level-up orchestration in steam-tools.

## Decisions

- **Parse `success` as the EResult.** Add a response model with an EResult `Success` field and keep `Result` as a fallback only if present; success requires `EResult.OK`. Rationale: matches Steam's actual payload and fixes all downstream counts. Alternative rejected: regex/JSON inspection in command code.
- **Parser returns craft targets, not an appId-keyed dictionary.** Each target carries `(AppId, Foil, Level)`, keyed by appId+foil for deduplication. Rationale: a game can expose both normal and foil rows, and level is needed for capacity. Alternative rejected: keeping a dictionary and special-casing collisions.
- **Round-robin craft loop with per-target capacity and exhaustion.** Normal target capacity is `max(0, 5 - level)`; foil capacity is `1` when craftable. Attempts cycle across non-exhausted targets; a Steam rejection marks that target exhausted for the invocation while other targets continue. The loop stops at the requested confirmed count, or when no target remains. With no count, it attempts all capacities until no target remains. Rationale: the badges page does not state how many complete sets a game has, so repeated attempts until rejection is the available signal. Alternative rejected: one craft per app (current broken behavior).
- **Filter/select logic kept in a testable helper.** Keep the selection/capacity loop pure where practical so unit tests can cover repeated levels, foil/normal, failures, and count caps without real Steam calls; the HTTP craft delegate is injected/seamed in tests. Rationale: current tests only cover formatting/parsing.
- **Reply counts.** `success` counts only confirmed `EResult.OK` crafts; `total` is the number of craft operations attempted (including rejected attempts), preserving the existing machine-readable format. Callers that need required badges compare success against their own target.

## Risks / Trade-offs

- [Probing after the last set causes one rejected `ajaxcraftbadge` call per game] → Mark target exhausted on rejection so no repeated hammering; keep the existing per-craft delay.
- [Steam may return a transient error rather than "no more sets"] → Treat that target as exhausted for this invocation and report it in totals; a later command call retries fresh.
- [Badge page pagination or rate limits] → Out of scope for this change; existing fetch behavior and error replies remain.

## Migration Plan

No persisted data or API contract migration. Deploy the updated plugin; existing level-up retries can call `CRAFTBADGES` again and now receive real counts.
