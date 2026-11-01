# Proposal

## Why

The supplied changelog is for ASF 6.3.11.7, describing changes since 6.3.10.6; ASFPlus currently builds against ASF 6.3.7.0. Updating the pinned ASF source to the requested 6.3.11.7 pre-release lets the repository consume those upstream fixes and verifies ASFPlus against the updated plugin API.

## What Changes

- Advance the ASF submodule to the exact upstream ASF 6.3.11.7 pre-release commit.
- Rebuild and test ASFPlus against that ASF source, making compatibility edits only if ASFPlus call sites require them.
- Update the ASF release-version marker in `.gitmodules` to `6.3.11.7` so the repository's ASF reference automation continues to receive a numeric version.
- Accept the pre-release status of ASF 6.3.11.7; this change does not claim stable-release support beyond the selected upstream version.
- Do not reimplement ASF core changes in ASFPlus; those arrive through the upstream submodule.

## Capabilities

This is an upstream dependency and plugin-compatibility update. ASFPlus has no direct call sites for the plugin APIs named in the changelog, and no ASFPlus behavioral requirements are being introduced or changed. Specs are intentionally skipped.

### New Capabilities

None.

### Modified Capabilities

None.

## Impact

- `ArchiSteamFarm` submodule commit and its tracking metadata in `.gitmodules`.
- The ASF API surface referenced by `ASFPlus` and `ASFPlus.Tests`; both projects reference the ASF source project.
- Build and test verification against the ASF 6.3.11.7 pre-release. The release-note API changes are not directly called from ASFPlus source today, so code changes may not be needed beyond the submodule update.
