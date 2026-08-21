## 1. Diagnose the Steam Settings Read

- [x] 1.1 Inspect the failing `/edit/settings` response at the request/parser boundary and classify the failure as transport/session, response-content, or field-shape related without exposing cookies, session identifiers, or full private HTML.
- [x] 1.2 Capture a sanitized fixture or deterministic test input that reproduces the observed failure and records the required privacy fields and comment permission representation.
- [x] 1.3 Verify whether the existing `/ajaxsetprivacy` endpoint and complete payload remain usable through ASF's public session-aware web-handler APIs; record the repair-versus-removal decision.

## 2. Repair the Supported Game Details Flow

- [x] 2.1 Update the settings parser to support the verified current Steam representations, validate every required privacy value and comment permission, and retain fail-closed behavior for missing or unsupported data.
- [x] 2.2 Update request handling or response classification as needed so session/network failures remain safe, are diagnosable through sanitized information, and never trigger a privacy POST without a complete trusted settings snapshot.
- [x] 2.3 Preserve the complete privacy payload, the targeted Game Details change, unrelated settings, and the required Profile privacy increase when requesting Public; verify Private never lowers Profile privacy.
- [x] 2.4 Ensure successful, read-failed, and Steam-rejected outcomes produce the specified Game Details command responses and never report a failed operation as success.

## 3. Remove the Command If No Reliable Flow Exists

- [x] 3.1 Not applicable: task 1.3 confirmed a reliable supported Steam read/update path, so `SETGAMEDETAILSPRIVACY` and `GAMEDETAILSPRIVACY` remain implemented.
- [x] 3.2 Not applicable: the removal branch was not selected; Game Details tests and documentation were retained and updated for the repair.

## 4. Verification and Documentation

- [x] 4.1 Add or update unit and request-boundary tests covering the observed valid response, selected-option and checked-input forms where supported, malformed/missing fields, request failure, payload preservation, and no POST on read failure.
- [x] 4.2 Run the complete test suite and relevant formatting/build checks; confirm existing Inventory privacy tests and behavior remain passing.
- [x] 4.3 Update `README.md` and `architecture.md` to describe the repaired behavior or the scoped Game Details command removal, including the safe failure behavior.
- [ ] 4.4 Perform an authenticated manual verification on a test bot when the repair branch is selected, exercising both `public` and `private`; otherwise verify the removal and Inventory regression checks.
