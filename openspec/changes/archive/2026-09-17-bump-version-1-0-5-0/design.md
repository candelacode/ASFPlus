## Context

See `proposal.md` for motivation. Current state: `<Version>1.0.4.0</Version>` in `Directory.Build.props` (root, line 6) flows into the assembly version, which the plugin's `Version` property returns (`typeof(ASFPlus).Assembly.GetName().Version`, per `github-autoupdate` spec). HEAD (`d1c211d`) is two commits ahead of tag `v1.0.4.0`. The `publish.yml` release job runs only on `refs/tags/*` pushes and publishes `ASFPlus.zip` (plugin DLL at zip root) plus SHA512SUMS via `ncipollo/release-action` with `immutableCreate: true` (re-creating an existing release fails). See `specs/github-autoupdate/spec.md` for the version/tag contract.

## Goals / Non-Goals

**Goals:**

- Ship HEAD's unreleased content (friend-invite command, ASF 6.3.9.6 reference) as release `v1.0.5.0` with a matching `1.0.5.0` binary.
- Keep the tag → version → autoupdate chain consistent so ASF clients detect the update.

**Non-Goals:**

- Any code, test, docs, or dependency changes beyond the single `<Version>` edit.
- Changing release workflow files, tag format, or versioning convention.

## Decisions

### Bump the third version segment to 1.0.5.0

Follow the repo's established convention (every feature commit since 1.0.0.0 incremented the third segment: badge-crafting → 1.0.0.0/1.0.1.0, profile-privacy → 1.0.2.0–1.0.4.0). Alternative of incrementing the fourth segment or jumping minor (1.1.0.0) considered and rejected — inconsistent with history for a single-command addition.

### Single commit for the bump, tag on top of it

Edit only `<Version>` in `Directory.Build.props`, commit, then tag that commit `v1.0.5.0`. Alternative of tagging HEAD directly rejected — the built DLL would still report `1.0.4.0`, violating the "binary version matches tag" requirement and leaving autoupdate unable to resolve the release as newer.

### Push commit first, verify CI, then push the tag

Pushing the version commit before the tag lets `ci.yml`/`publish.yml` (non-tag path) validate the build without triggering an immutable release. Alternative of pushing both at once is faster but risks creating a broken immutable release that cannot be re-created without deleting the tag/release.

## Risks / Trade-offs

- [Tag pushed before version commit is verified] → Mitigation: push commit first, wait for green CI, then create/push tag.
- [Immutable release created from a bad build] → Mitigation: local `dotnet build` verification before push; if a bad release ships, delete tag + release and re-tag (documented fallback, not the plan).
- [`v` prefix handling] → No concern: `github-tag-version-parsing` spec already covers `v1.0.5.0` → `1.0.5.0`; tag with the `v` prefix per repo convention (`v1.0.0.0`…`v1.0.4.0`).

## Migration Plan

1. Bump `<Version>` to `1.0.5.0`, verify build, commit, push; confirm CI green.
2. Create annotated tag `v1.0.5.0` on that commit, push tag; `publish.yml` release job builds artifacts and creates GitHub release `ASFPlus v1.0.5.0`.
3. Verify the release contains `ASFPlus.zip` (DLL at root) and clients can update from 1.0.4.0.
4. Rollback: delete remote/local tag and the GitHub release before clients update; revert the version commit. After client uptake, rollback means shipping a newer 1.0.6.0 instead.
