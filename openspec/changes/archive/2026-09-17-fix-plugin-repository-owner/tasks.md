## 1. Repository Owner Fix

- [x] 1.1 Change `RepositoryName` in `ASFPlus/ASFPlus.cs` to `"jcarloscandela/ASFPlus"` and verify no `candelacode` reference remains in the file
- [x] 1.2 Update the `RepositoryName` assertion in `ASFPlus.Tests/ASFPlusTests.cs` to `"jcarloscandela/ASFPlus"` and verify the test passes
- [x] 1.3 Replace `candelacode/ASFPlus` GitHub links with `jcarloscandela/ASFPlus` in `README.md` and `architecture.md`, and point `PackageProjectUrl`/`RepositoryUrl` in `Directory.Build.props` at the correct repo while keeping `Authors`/`Company` unchanged; verify with a repo-wide grep that remaining `candelacode` hits are only the intentional identity strings and archived planning docs

## 2. Version Bump and Release

- [x] 2.1 Bump `<Version>` in `Directory.Build.props` from `1.0.5.0` to `1.0.6.0` and verify `git diff` shows only the intended metadata edits
- [x] 2.2 Build the plugin locally and run the full test suite, verifying the DLL reports assembly version `1.0.6.0` and all tests pass
- [x] 2.3 Commit the fix plus bump and push, then verify CI (`ci.yml` / `publish.yml` non-tag path) is green before tagging
- [x] 2.4 Create annotated tag `v1.0.6.0` on the bump commit, push it, and verify the `publish.yml` release job triggers on `refs/tags/v1.0.6.0`
- [x] 2.5 Verify GitHub release `ASFPlus v1.0.6.0` exists with `ASFPlus.zip` (containing `ASFPlus.dll` at zip root, version `1.0.6.0`) and SHA512SUMS attached, then move the `Latest` pointer to `v1.0.6.0` and verify `/releases/latest` resolves to it

## 3. Update Verification

- [ ] 3.1 After manually installing `1.0.6.0` and restarting ASF, verify in the live ASF logs that the plugin reports local version `1.0.6.0` and its stable-channel update check queries `jcarloscandela/ASFPlus` without `NotFound`; while `v1.0.6.0` remains Latest, verify the remote version is `1.0.6.0` and no newer update is offered. Keep this task pending until live ASF evidence is available.
- [x] 3.2 Document that installs on ≤ `1.0.5.0` must install `v1.0.6.0` manually once (they query the nonexistent repo and cannot self-heal), and verify the release notes carry that note

## Archive Verification Notes

Archived with the user's explicit approval to retain task 3.1 unchecked. The user reported that ASF works correctly, but live logs were not supplied for independent verification. Unauthenticated repository access returned HTTP 404; public accessibility remains unverified.

At archive time, the current checkout's Release build and filtered repository-name test were blocked by CA1861 errors in `ASFPlus.Tests/BadgeCraftingCommandTests.cs` at lines 92, 99, and 114. No test code was changed during archiving. Main-spec validation passed for all 12 specs.
