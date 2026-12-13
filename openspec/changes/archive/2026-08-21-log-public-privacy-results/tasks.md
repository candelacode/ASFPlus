## 1. Public Privacy Outcome Logging

- [x] 1.1 Add info-level per-bot logging for successful Public Inventory and Game Details changes, including the bot, setting, requested value, and success outcome.
- [x] 1.2 Add info-level per-bot logging for Public requests that fail because the target is unavailable, current settings cannot be read, or the change cannot be applied.
- [x] 1.3 Ensure the new logging path is limited to Public requests, preserves existing chat responses, and does not include session data, privacy payloads, or page contents.
- [x] 1.4 Verify multi-bot selectors produce an independent outcome log for each target bot.

## 2. Tests

- [x] 2.1 Add tests covering successful Public Inventory and Game Details outcome messages at info level.
- [x] 2.2 Add tests covering unavailable-target, read-failure, and change-failure Public outcome messages.
- [x] 2.3 Add a regression test confirming Private Inventory and Game Details operations do not produce public-outcome logs and existing response formatting remains unchanged.

## 3. Documentation and Verification

- [x] 3.1 Document representative Public privacy success and failure info logs in the profile privacy operator documentation.
- [x] 3.2 Run the complete test suite and relevant build/format checks, confirming existing privacy behavior remains passing.
