## Why

Two commits have landed since tag `v1.0.4.0` (the `ADDFRIEND` friend-invite command plus an automatic ArchiSteamFarm reference update to 6.3.9.6), but `<Version>` in `Directory.Build.props` is still `1.0.4.0` and no new tag exists. ASF's GitHub-based autoupdate compares the plugin's assembly version against release tags, and the `publish.yml` release job only runs on `refs/tags/*` pushes — so without a version bump and tag, the new command can never be distributed as an update.

## What Changes

- Bump `<Version>` in `Directory.Build.props` from `1.0.4.0` to `1.0.5.0`, following the established pattern of incrementing the third segment for new commands (1.0.0.0 → 1.0.1.0 → … → 1.0.4.0).
- Commit the bump on top of HEAD (`d1c211d Add ADDFRIEND friend-invite command`) so the tagged build contains the friend-invite feature and the ASF 6.3.9.6 reference.
- Create and push tag `v1.0.5.0` so `publish.yml` builds release artifacts (`ASFPlus.zip` at zip root, SHA512SUMS) and creates the GitHub release `ASFPlus v1.0.5.0`.
- No code, command behavior, test, or documentation changes — release mechanics only.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `github-autoupdate`: Instantiate the existing version/tag-match requirements for this release — the built DLL SHALL report `1.0.5.0` and the release tag SHALL be `v1.0.5.0` so ASF update checks resolve the new release.

## Impact

- Affected file: `Directory.Build.props` (`<Version>` only).
- Affected systems: GitHub tag `v1.0.5.0`, `publish.yml` release job (tag push triggers artifact build + GitHub release with `ASFPlus.zip` and SHA512SUMS), ASF autoupdate clients polling `candelacode/ASFPlus` releases.
- No API, command, dependency (beyond the already-landed ASF 6.3.9.6 submodule bump), or spec-behavior changes outside the version value itself.
- Assumption: `1.0.5.0` / `v1.0.5.0` is the correct next version per the repo's third-segment increment convention for feature additions. If a different segment is wanted, adjust before applying.
