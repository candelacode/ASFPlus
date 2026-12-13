# Proposal

## Why

ASFPlus currently pins ArchiSteamFarm (ASF) 6.3.7.0, while the supplied release notes describe ASF 6.3.10.6. Updating the pinned upstream dependency will bring in ASF's fixes and ensure ASFPlus is rebuilt against the newer plugin API, including its intentional trading API compatibility changes.

## What Changes

- Advance the ASF submodule to the upstream 6.3.10.6 release.
- Resolve any ASFPlus plugin build or test failures caused by the updated APIs; use current APIs where ASFPlus code requires them.
- Verify the plugin and its tests build against the updated ASF source.
- Do not reimplement ASF core features or release-note changes in ASFPlus; they arrive with the upstream submodule.

## Capabilities

This is an upstream dependency maintenance and compatibility update, with no new or modified ASFPlus behavioral requirements. Specs are intentionally skipped.

### New Capabilities

None.

### Modified Capabilities

None.

## Impact

- `ArchiSteamFarm` git submodule pin and the ASF API surface referenced by `ASFPlus`.
- ASFPlus build and test projects. The pinned ASF sources currently expose the older `Trading.GetInventorySets` signature and do not contain `Bot.GetRequiredHandler`; ASFPlus source itself currently has no direct uses of the plugin API methods called out in the release note.
