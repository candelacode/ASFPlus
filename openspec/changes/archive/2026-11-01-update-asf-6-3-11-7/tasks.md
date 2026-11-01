# Tasks

## 1. Pin the ASF pre-release

- [x] 1.1 Resolve and check out the upstream `6.3.11.7` tag in the `ArchiSteamFarm` submodule; verify `git -C ArchiSteamFarm describe --tags --exact-match` reports `6.3.11.7`.
- [x] 1.2 Update the ASF release-version marker in `.gitmodules` to `6.3.11.7`; verify it remains numeric for `bump-asf-reference.yml` and the superproject pins the exact `6.3.11.7` tag commit.

## 2. Confirm plugin API compatibility

- [x] 2.1 Review ASFPlus and test-project compiler diagnostics and call sites for the changed ASF APIs; migrate only affected calls and verify no incompatible call sites remain (or record that no migration was needed).
- [x] 2.2 If compatibility edits are needed, add or update focused ASFPlus tests for the affected behavior and verify those tests pass against the updated ASF project reference.

## 3. Verify the integrated update

- [x] 3.1 Build ASFPlus against the pinned ASF 6.3.11.7 source and verify the build succeeds.
- [x] 3.2 Run `dotnet test ASFPlus.Tests/ASFPlus.Tests.csproj` and verify all tests pass against the same ASF checkout.
- [x] 3.3 Review the final superproject and submodule diffs; verify only the intended ASF pin, tracking metadata, and any necessary compatibility edits are included.
