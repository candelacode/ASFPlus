## Why

ASF plugin autoupdate is broken: the plugin declares `RepositoryName = "candelacode/ASFPlus"`, but the repository actually lives at `github.com/jcarloscandela/ASFPlus`. Every update check GETs `https://api.github.com/repos/candelacode/ASFPlus/releases/latest`, receives `NotFound` after 5 retries, and no update is ever offered. The fix is a one-line owner correction, shipped as version `1.0.6.0` with tag `v1.0.6.0` and a new GitHub release.

## What Changes

- Change `RepositoryName` in `ASFPlus/ASFPlus.cs` from `"candelacode/ASFPlus"` to `"jcarloscandela/ASFPlus"`.
- Update the `RepositoryName` assertion in `ASFPlus.Tests/ASFPlusTests.cs` to the corrected value.
- Replace stale `candelacode/ASFPlus` GitHub links with `jcarloscandela/ASFPlus` in `README.md` (releases link, clone URL) and `architecture.md` (autoupdate reference).
- Point the package `PackageProjectUrl` / `RepositoryUrl` metadata in `Directory.Build.props` at `github.com/jcarloscandela/ASFPlus` (currently derived from `Company=candelacode`); keep the `Authors`/`Company` identity strings unchanged.
- Bump `<Version>` in `Directory.Build.props` from `1.0.5.0` to `1.0.6.0`, then create and push tag `v1.0.6.0` so `publish.yml` builds `ASFPlus.zip` + SHA512SUMS and creates release `ASFPlus v1.0.6.0`.
- No command behavior, test logic (beyond the corrected assertion), or workflow file changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `github-autoupdate`: `RepositoryName` SHALL be `"jcarloscandela/ASFPlus"` so ASF update checks hit the real repository; the built DLL SHALL report `1.0.6.0` and the release tag SHALL be `v1.0.6.0`.

## Impact

- Affected code: `ASFPlus/ASFPlus.cs` (`RepositoryName` only); affected test: `ASFPlusTests.cs` (assertion value only).
- Affected docs/metadata: `README.md`, `architecture.md`, `Directory.Build.props` URLs + `<Version>`.
- Affected systems: GitHub tag `v1.0.6.0`, `publish.yml` release job, ASF autoupdate clients.
- Migration note (not a code break): installs on ≤ `1.0.5.0` query the nonexistent `candelacode` repo and can never self-heal via autoupdate — operators must install `v1.0.6.0` manually once (download `ASFPlus.zip` from the new release); subsequent updates resume automatically.
- Assumption: `jcarloscandela/ASFPlus` is the canonical repo location (confirmed: git remote pushes to `github.com/jcarloscandela/ASFPlus.git`); `1.0.6.0` / `v1.0.6.0` is the requested next version.
