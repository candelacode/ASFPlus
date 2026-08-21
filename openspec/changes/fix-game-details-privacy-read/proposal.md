## Why

`SETGAMEDETAILSPRIVACY soymongolo6913 public` currently returns `Failed to read current privacy settings.` before any update is sent. The command depends on scraping Steam's profile settings page, and a changed response shape or failed session request can make the fail-closed parser reject the page. This change will identify and correct the supported read/update flow without risking an unintended privacy overwrite, or remove the Game Details command if Steam no longer exposes a reliable path.

## What Changes

- Diagnose why the current Steam settings response cannot be parsed or fetched, including response status/content and current field names.
- Update the Game Details privacy read and change flow to support the current Steam response while preserving all unrelated privacy settings.
- Add regression coverage for the observed response shape, malformed/unavailable responses, and the no-update-on-read-failure guarantee.
- If no reliable supported Steam flow exists, remove `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY`, its documentation, and its tests rather than retaining a command that cannot work predictably.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `profile-privacy`: Make the Game Details privacy command reliably report and apply supported changes, or explicitly remove that command when the Steam integration is no longer viable; preserve fail-closed behavior when current settings cannot be read.

## Impact

- Affected implementation: `PrivacyCommand`, `PrivacyWebRequest`, `PrivacyHtmlParser`, command dispatch, and related tests.
- Affected documentation: `README.md` and `architecture.md` if the command is changed or removed.
- External dependency: Steam Community profile settings HTML and `ajaxsetprivacy` behavior, accessed through ASF's public web-handler APIs.
- No changes are planned to Inventory privacy behavior or to unrelated profile privacy settings.
