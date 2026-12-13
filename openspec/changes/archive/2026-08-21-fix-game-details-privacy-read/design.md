## Context

The existing command reads `/edit/settings`, parses the response into all privacy fields, and only then posts the complete privacy payload to `/ajaxsetprivacy`. The parser fails closed when a required value is absent or unparsable, which prevents an accidental overwrite but currently hides whether the cause is a request/session failure or a Steam HTML change. ASF's privacy helpers used by this plugin are public, while ASF's higher-level privacy implementation is internal.

See `proposal.md` for the motivation and `specs/profile-privacy/spec.md` for the required externally visible behavior.

## Goals / Non-Goals

**Goals:**

- Establish whether the failure is caused by the settings request, authentication/session state, or an unsupported Steam response shape.
- Make the read path recognize only verified, current representations of every value required to preserve unrelated settings.
- Keep the update fail-closed: no privacy POST is allowed when the current settings are not trustworthy.
- Preserve the existing public ASF web-handler approach and the automatic Profile increase needed when Game Details becomes public.
- Define a clean removal path for the Game Details command if Steam provides no reliable supported read/update flow.

**Non-Goals:**

- Changing Inventory privacy behavior.
- Replacing ASF internals or adding a new Steam API dependency.
- Broadening the command to modify other privacy settings or changing access control.

## Decisions

### Investigate the boundary before changing behavior

First inspect the actual GET result at the request/parser boundary using sanitized diagnostics or a captured fixture. Diagnostics must identify response availability and the missing or unexpected fields without logging cookies, session identifiers, or full private HTML. This distinguishes transport/session failure from parser drift and prevents speculative parser changes.

### Keep a strict, explicit parser contract

Extend the parser only for response forms confirmed from Steam or a reproducible fixture. Validate every required privacy value against the supported `ECommunityPrivacy` values and validate comment permission before treating the settings as complete. Do not infer missing values from defaults or accept arbitrary numeric values merely because they parse as integers.

An alternative is to post only the requested field, but that risks losing unrelated settings because Steam's endpoint currently accepts a complete privacy object. Retaining the read-and-patch model is safer and preserves the existing contract.

### Reuse the existing request flow

Continue using ASF's public session-aware GET and POST helpers, the profile settings URL as the referer, and the existing complete payload. This avoids duplicating authentication logic or depending on ASF internal APIs. Request failures, empty content, parse failures, and non-OK Steam results remain distinct internal failure points but map to the specified user-facing outcomes.

### Use an explicit removal gate

If investigation shows that `/edit/settings` or `/ajaxsetprivacy` cannot reliably provide the required values/change through supported public ASF APIs, do not weaken the parser or silently claim success. Remove only `SETGAMEDETAILSPRIVACY` and `GAMEDETAILSPRIVACY`, remove their documentation and tests, and retain Inventory privacy. The implementation must update the capability delta to record the removal rather than leaving a specification that promises an unavailable command.

## Risks / Trade-offs

- [Steam changes the page again] -> Keep parsing narrowly validated, retain fail-closed behavior, and cover representative fixtures so future failures cannot overwrite settings.
- [The failure is caused by expired or invalid session state rather than HTML] -> Report the read failure without posting and make the request boundary diagnosable without exposing credentials.
- [Steam's endpoint accepts a changed payload but silently ignores a field] -> Treat only an explicit successful response as success and test the serialized payload for the targeted and preserved fields.
- [Removal breaks operators using the command] -> Remove only the nonfunctional Game Details command, document the breaking change, and leave Inventory privacy commands unchanged.
- [Live Steam behavior cannot be reproduced in unit tests] -> Use sanitized response fixtures and request/response boundary tests; perform a manual authenticated verification during implementation when credentials and a test bot are available.

## Migration Plan

1. Capture the failing response characteristics and add a sanitized regression fixture or request-boundary test.
2. If a supported response/update path exists, update parsing/request handling, run the test suite, and manually verify both `public` and `private` on a test bot.
3. If no reliable path exists, remove the Game Details command, update the delta spec and documentation, and verify that Inventory commands and unrelated privacy behavior remain intact.
4. Roll back by reverting the parser/request changes, or restore the command only if a verified supported Steam flow is available; never restore a command known to fail closed for every request.
