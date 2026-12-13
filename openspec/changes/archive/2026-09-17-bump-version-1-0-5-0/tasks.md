## 1. Version Bump

- [x] 1.1 Bump `<Version>` in `Directory.Build.props` from `1.0.4.0` to `1.0.5.0` and verify `git diff` shows only that single-line change
- [x] 1.2 Build the plugin locally and verify the produced `ASFPlus.dll` reports assembly version `1.0.5.0`
- [x] 1.3 Commit the bump and push, then verify CI (`ci.yml` / `publish.yml` non-tag path) is green before tagging

## 2. Tag and Release

- [x] 2.1 Create annotated tag `v1.0.5.0` on the version-bump commit and verify `git describe --tags` resolves to `v1.0.5.0`
- [x] 2.2 Push tag `v1.0.5.0` and verify the `publish.yml` release job triggers on `refs/tags/v1.0.5.0`
- [x] 2.3 Verify GitHub release `ASFPlus v1.0.5.0` exists with `ASFPlus.zip` (containing `ASFPlus.dll` at zip root) and SHA512SUMS attached

## 3. Update Verification

- [x] 3.1 Verify ASF update check from a `1.0.4.0` install resolves `v1.0.5.0` as the newer release (tag parses to `1.0.5.0` per the `v`-prefix stripping behavior)
- [x] 3.2 Verify the updated install reports plugin version `1.0.5.0` and the `ADDFRIEND` command is available
