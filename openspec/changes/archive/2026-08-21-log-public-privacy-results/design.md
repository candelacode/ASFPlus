## Context

The privacy command resolves one or more target bots and processes each target independently in `ResponseSetPrivacyForBot`. That flow already distinguishes disconnected targets, read failures, successful changes, and rejected changes, while `Bot.ArchiLogger` is the repository's established operator-console logging interface.

See `proposal.md` for the motivation and `specs/profile-privacy/spec.md` for the observable logging contract.

## Goals / Non-Goals

**Goals:**

- Emit one info-level outcome log per target bot for Public Inventory and Game Details requests.
- Include only operational identifiers and outcome information: bot name, setting, requested Public value, and success/failure category.
- Log failures at info level as requested, while preserving the current chat responses and privacy update behavior.
- Keep logging independent for multi-bot commands so one bot's result does not hide another's.

**Non-Goals:**

- Logging Private requests as public-privacy outcomes.
- Changing Steam payloads, privacy mutation rules, access control, or command response text.
- Adding a separate console, file, telemetry, or third-party logging dependency.

## Decisions

### Use the existing ASF bot logger

Call the target bot's established logger at info level rather than writing directly to stdout or introducing a new logging abstraction. ASF owns the console routing and log formatting, and the bot logger keeps the message associated with the correct target bot.

An alternative is to use `ASF.ArchiLogger`, but that loses the natural target-bot context and is less consistent with existing per-bot operational logs.

### Log at the per-bot operation boundary

Determine whether the requested value is Public in the per-bot privacy operation, then log each terminal outcome: unavailable target, current-settings read failure, successful change, or failed change. This ensures `@ALL` and other multi-target selectors generate independent records and avoids logging invalid command syntax or unresolved bot selectors as successful attempts.

### Keep messages safe and stable

Messages should contain the bot name, Inventory or Game Details setting, Public value, and a concise outcome category. They must not include session data, serialized privacy payloads, or page contents. Private requests do not use the new public-outcome log path.

## Risks / Trade-offs

- [Info-level failure logs may be less visually prominent] -> Use an explicit failure outcome in the message while honoring the requested info severity.
- [A multi-bot command can produce many log entries] -> Keep one concise entry per target bot, matching the existing per-bot operation model.
- [Logger text becomes an operational dependency] -> Test the public success and failure message paths and keep wording stable and setting-specific.
- [A future failure path is added without logging] -> Centralize public outcome logging around the existing per-bot terminal branches and cover each current failure category.

## Migration Plan

1. Add public-outcome logging to the per-bot privacy operation and retain all current return values and chat responses.
2. Add tests for public Inventory/Game Details success and failure paths, plus a guard that private operations do not emit the public-outcome log.
3. Update operator documentation with representative info-log messages.
4. No data migration or rollback step is required; reverting the logging calls restores the previous behavior without changing privacy settings.
