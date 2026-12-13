## Why

ASF plugin autoupdate is broken: the plugin declares a stale `RepositoryName` that does not match the repository's canonical location (`candelacode/ASFPlus`). Every update check GETs the wrong `https://api.github.com/repos/.../releases/latest`, receives `NotFound` after 5 retries, and no update is ever offered. The fix is a one-line owner correction, shipped as version `1.0.6.0` with tag `v1.0.6.0` and a new GitHub release.

## What Changes

- Set `RepositoryName` in `ASFPlus/ASFPlus.cs` to the canonical `"candelacode/ASFPlus"`.
- Update the `RepositoryName` assertion in `ASFPlus.Tests/ASFPlusTests.cs` to the corrected value.
- Point `candelacode/ASFPlus` GitHub links in `README.md` (releases link, clone URL) and `architecture.md` (autoupdate reference) at the canonical repository location.
- Point the package `PackageProjectUrl` / `RepositoryUrl` metadata in `Directory.Build.props` at `github.com/candelacode/ASFPlus`; keep the `Authors`/`Company` identity strings unchanged.
- Bump `<Version>` in `Directory.Build.props` from `1.0.5.0` to `1.0.6.0`, then create and push tag `v1.0.6.0` so `publish.yml` builds `ASFPlus.zip` + SHA512SUMS and creates release `ASFPlus v1.0.6.0`.
- No command behavior, test logic (beyond the corrected assertion), or workflow file changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `github-autoupdate`: `RepositoryName` SHALL be `"candelacode/ASFPlus"` so ASF update checks hit the canonical repository; the built DLL SHALL report `1.0.6.0` and the release tag SHALL be `v1.0.6.0`.

## Impact

- Affected code: `ASFPlus/ASFPlus.cs` (`RepositoryName` only); affected test: `ASFPlusTests.cs` (assertion value only).
- Affected docs/metadata: `README.md`, `architecture.md`, `Directory.Build.props` URLs + `<Version>`.
- Affected systems: GitHub tag `v1.0.6.0`, `publish.yml` release job, ASF autoupdate clients.
- Migration note (not a code break): installs on ≤ `1.0.5.0` query a stale repository location and can never self-heal via autoupdate — operators must install `v1.0.6.0` manually once; subsequent updates resume automatically.
- Assumption: `candelacode/ASFPlus` is the canonical repo location; `1.0.6.0` / `v1.0.6.0` is the requested next version.
