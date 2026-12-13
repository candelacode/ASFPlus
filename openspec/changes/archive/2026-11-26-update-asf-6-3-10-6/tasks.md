# Tasks

## 1. Pin the requested ASF release

- [ ] 1.1 Resolve the upstream commit for ASF 6.3.10.6, update the `ArchiSteamFarm` submodule pointer, and verify the checked-out ASF version identifies the requested release.

## 2. Ensure plugin API compatibility

- [ ] 2.1 Review ASFPlus and test-project call sites against the updated ASF API (including obsolete handler access and changed trading signatures); migrate any affected calls and verify there are no remaining incompatible call sites, or that no migration was needed.
- [ ] 2.2 If compatibility edits are needed, add or update focused tests for affected plugin behavior and verify those tests pass with the updated ASF project reference.

## 3. Verify integration

- [ ] 3.1 Build the ASFPlus project against the pinned ASF release and verify the build succeeds without API compatibility errors.
- [ ] 3.2 Run the ASFPlus test suite and verify all tests pass against ASF 6.3.10.6.
- [ ] 3.3 Review the final diff and verify it contains the intended ASF submodule pin plus only necessary ASFPlus compatibility edits.
