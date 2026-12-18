# Design

## Context

See `proposal.md` - Why. Current state relevant to the approach:

- `BadgeCraftingCommand.ResponseCraftBadge` fetches craftable badge targets from the badges page, then `CraftAvailableBadgesAsync` round-robins targets with capacity `5 - level` for normal badges and `1` for foil badges. Each attempt calls `BadgeCraftingWebRequest.CraftBadge`, which posts `levels=1` to `ajaxcraftbadge`.
- `CraftBadge` calls `UrlPostToJsonObjectWithSession<CraftBadgeResponse>` with default options and `maxTries = 5`. A rejected `ajaxcraftbadge` request (HTTP 500, typically when a target's sets are exhausted) is retried five times and logs six WARN lines plus debug lines per probe.
- `FetchCraftableBadgeDict` and each `CraftBadge` call resolve `GetAbsoluteProfileURL()`; the command path does not pass the `OnBotCommand` cancellation token down to crafting or delays.
- Existing IPC endpoints (`BotConfigController` under `Api/BotConfig`) inherit `ArchiController`, use ASF IPC authentication, validate requests with `BotConfigRequestValidator`, and return `GenericResponse<T>`.
- Plugin tests are xUnit under `ASFPlus.Tests`; controller tests instantiate controllers directly and request validators are tested as pure helpers.

## Goals / Non-Goals

**Goals:**

- Make expected craft rejection an explicit single-attempt outcome without ASF retry/log noise.
- Make crafting cancellable end to end and return structured counts for both command and API callers.
- Expose an authenticated, validated, exact-bot endpoint for automation.
- Keep the existing command name, access checks, and reply format compatible for manual callers.

**Non-Goals:**

- Adopting Steam's multi-level bulk craft parameter (`levels > 1`) or scanning gamecards pages to pre-compute available sets.
- Changing the craft algorithm's capacity rules, per-attempt 800 ms delay, or round-robin order.
- Changing CS item forwarding/startup scan behavior.
- Changing `/Api/BotManager`, `/Api/BotConfig`, or existing command routing for other commands.

## Decisions

### 1. Treat HTTP 4xx/5xx craft responses as one non-retryable attempt

Call `UrlPostToJsonObjectWithSession` with:
`requestOptions: EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.ReturnServerErrors | EWebRequestOptions.AllowInvalidBodyOnErrors`
and `maxTries: 1`.

`ReturnServerErrors` and `ReturnClientErrors` make ASF return the error response instead of looping in `WebBrowser.UrlPostToJsonObject`; `AllowInvalidBodyOnErrors` avoids the invalid-body warning when Steam returns a non-JSON 500 body; `maxTries: 1` bounds transport errors/timeouts to one request instead of up to five.

Rationale: a rejected craft (including HTTP 500 when no sets remain) is the plugin's existing exhaustion signal. Retrying the same request five times is deterministic noise and adds seconds per target. The higher-level command/level-up retry re-fetches the badges page and retries remaining targets later. Alternative rejected: keeping per-attempt retries for only transport errors, because it would still multiply the 90-second ASF connection timeout by up to five per target.

`BadgeCraftingWebRequest.CraftBadge` returns a small outcome enum (`Crafted`, `Rejected`, `TransportError`), distinguishing a non-OK/invalid response from a missing response. Cancellation propagates as `OperationCanceledException`; only non-cancellation failures map to an outcome.

### 2. Structured counts shared by command and API

Introduce an internal craft-run result carrying `Crafted`, `Attempted`, and `Rejected` counts (rejected attempts equal exhausted targets because a failed target is removed from the active list). `CraftAvailableBadgesAsync` accepts a craft delegate/interaction seam as it does today for unit tests and returns this result.

- Rejected and transport-failed attempts are removed from the active target list and do not stop other targets (preserving existing failure tolerance).
- The command still formats `<bot> Crafted <success>/<total> badge(s) successfully.` with `total = Attempted`, and the no-craftable error reply remains `<bot> Error: No craftable badges found.`.
- One summary line per run is logged through the bot logger: crafted, attempted, rejected. Per-rejection warnings from the plugin are not emitted; only ASF's own single DEBUG status line for the HTTP response may remain.

### 3. Propagate cancellation through the crafting pipeline

`ASFPlus.OnBotCommand` passes its cancellation token to `ResponseCraftBadgeCommand`, which passes it to `ResponseCraftBadge`, the target loop, `BadgeCraftingWebRequest.FetchCraftableBadgeDict`/`CraftBadge`, and the `Task.Delay(800, cancellationToken)`. The API controller passes the request cancellation token. Cancellation stops future attempts and does not return a success result.

### 4. Add a dedicated authenticated `POST /Api/BadgeCrafting/Craft` endpoint

Add `BadgeCraftingController : ArchiController` with `[Route("Api/BadgeCrafting")]` and `[HttpPost("Craft")]`, accepting:
`CraftBadgesRequest(string BotName, int? Count = null)` and returning `GenericResponse<BadgeCraftResult>` with `Crafted`, `Attempted`, `Rejected`, and `Message`.

Validation and error mapping:

- Reuse `BotConfigRequestValidator.IsValidBotName` for the bot name and add count validation (must be null or positive).
- Resolve the exact bot through `Bot.GetBot(botName)` and reject identity/SteamID resolution that does not equal the requested bot name; no wildcard/pattern expansion.
- Map `invalid-request` to 400, unknown bot to 404, bot not connected to 409, and badges-page fetch failure to 503.
- No craftable badges returns 200 with `Crafted=0, Attempted=0, Rejected=0` and the existing no-craftable message; partial crafts return 200 with counts.
- Share the core method with `BadgeCraftingCommand` so both paths run identical fetch/craft/result logic and formatting helpers.

Alternatives rejected: extending `/Api/Command` with another command text contract (keeps raw-string parsing and weak validation); adding the action to `BotConfigController` (controller is dedicated to config files/status and has a fixed action-count security test).

### 5. Reuse the resolved profile path once per run

Resolve the profile path once in `FetchCraftableBadgeDict` and pass it to each `CraftBadge` call, with cancellation tokens on all Steam requests. This removes repeated profile URL resolution from the hot loop without changing URL semantics.

### 6. Tests and documentation

- Pure unit tests for outcome mapping/count aggregation, repeated-level/foil/capacity behavior, rejection continuation without retry, and cancellation.
- Request validation tests; controller tests for error status mapping and result shape using a service seam; security test asserting `ArchiController`, route `Api/BadgeCrafting`, no `AllowAnonymous`, and expected action count.
- Regression test that a rejected craft is only attempted once by the injected craft delegate.
- Update `architecture.md`, `README.md`, `CHANGELOG.md`, and bump the 4-part plugin version.

## Risks / Trade-offs

- [HTTP 500 may occasionally be a transient Steam failure rather than no remaining sets] -> The target is removed for this invocation as before; the command returns partial counts and a level-up retry/re-run fetches badges fresh and retries remaining targets.
- [`maxTries: 1` also removes automatic retries for transient transport failures] -> Latency is bounded and the failure is reported cleanly; caller-level retry (manual or level-up retry) remains the recovery path.
- [One DEBUG `InternalRequest ... InternalServerError` line per rejected probe may remain in ASF logs] -> This comes from ASF's internal request logger; avoiding it would require bypassing `ArchiWebHandler`, which is not worth the session/cookie risk. WARN spam and retry delays are eliminated.
- [Endpoint rollout before steam-tools update] -> Keep the existing command path working; the endpoint is additive and steam-tools switch can be deployed after the plugin release.
- [Controller auth bypass regression] -> Inherit `ArchiController`, add no anonymous attributes, and enforce with a security test.

## Migration Plan

No database or configuration migration. Release a new plugin patch version with the endpoint and quieter request handling, update README/CHANGELOG, and keep the existing `CRAFTBADGES` command contract. Rollback is a code revert to default request options and command-only behavior; no persisted state depends on the endpoint.
