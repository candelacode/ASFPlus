## Why

Public Inventory and Game Details privacy changes currently return a chat response but do not leave an informational audit trail in the ASF console. Operators need to see which bot was made public and which public-privacy attempts failed, especially when commands target multiple bots.

## What Changes

- Log an info-level message through ASF's bot logger for each public Inventory or Game Details privacy attempt.
- Log an info-level success result identifying the bot and setting when the public change succeeds.
- Log an info-level failure result identifying the bot, setting, and safe failure outcome when the attempt is not connected, cannot read settings, or cannot apply the change.
- Leave private privacy changes and existing user-facing command responses unchanged.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `profile-privacy`: Add informational console logging for public Inventory and Game Details privacy outcomes, including failures.

## Impact

- Affected implementation: `PrivacyCommand` and its per-bot privacy operation flow.
- Affected tests: privacy command tests for public success/failure logging and unchanged private behavior.
- Affected documentation: profile privacy logging behavior in `README.md` and/or `architecture.md`.
- No new dependencies, APIs, access-control changes, or privacy payload changes.
