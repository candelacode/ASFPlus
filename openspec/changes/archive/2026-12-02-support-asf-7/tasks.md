# Tasks

## 1. Pin ASF 7 pre-release

- [x] 1.1 Advance the `ArchiSteamFarm` submodule to the latest `7.0.0.x` tag and record the exact tag in `.gitmodules`/submodule pointer.
- [x] 1.2 Install the required .NET 11 SDK locally and in CI; verify `dotnet --version` meets the build requirement.

## 2. Migrate plugin API to V7

- [x] 2.1 Rename `IBotCommand2` → `IBotCommand` (and any `IBotTradeOffer2`-family uses) in `ASFPlus/ASFPlus.cs`; update extracted standalone enum references.
- [x] 2.2 Add trailing `CancellationToken` to implemented async members (`OnLoaded` and any others flagged by the compiler); thread tokens through awaits where applicable.
- [x] 2.3 Remove or replace any uses of APIs that V7 deleted as obsolete; verify zero `Obsolete` warnings against the V7 reference.

## 3. Dual-asset releases (V6/V7)

- [x] 3.1 Update the release workflow to produce `ASFPlus-V6.zip` (from the `asf-v6` maintenance branch) and `ASFPlus-V7.zip` (current source) with the plugin DLL at each zip root.
- [x] 3.2 Verify `GetTargetReleaseURL` (including `v`-prefix stripping) resolves the correct asset per ASF major version; add/adjust tests for V6 vs V7 resolution.

## 4. Verify integration

- [x] 4.1 Build ASFPlus against the pinned ASF 7 tag with no errors.
- [x] 4.2 Run the full test suite green against ASF 7.
- [x] 4.3 Review the final diff: intended submodule pin + only necessary compatibility edits.

## 5. Cutover to ASF 7.0.0.11 stable

- [x] 5.1 Advance the submodule from `7.0.0.9` to the `7.0.0.11` tag (verified: no plugin API changes in range); rebuild and re-run tests.
- [x] 5.2 Publish the stable release: tag `v2.0.0` (no hyphen, so `prerelease: false` and `makeLatest: true`), letting CI attach `ASFPlus-V6.zip` (from `origin/asf-v6`) and `ASFPlus-V7.zip`; then verify `releases/latest` resolves to `v2.0.0` and smoke-test the V7 asset on ASF `7.0.0.11`. Done 2026-12-02: release `v2.0.0` published, `/latest` resolves to it with both zips.
