## Context

See `proposal.md` for motivation. Current state: `ASFPlus/ASFPlus.cs:32` declares `RepositoryName => "candelacode/ASFPlus"`, so ASF stable-channel update checks GET `/repos/candelacode/ASFPlus/releases/latest`, which 404s (verified in the operator's ASF log: `NotFound` after 5 retries). The git remote is `github.com/jcarloscandela/ASFPlus.git`, tags `v1.0.0.0`…`v1.0.5.0` and releases live there. `<Version>` is `1.0.5.0`. The `publish.yml` release job runs only on `refs/tags/*` with `immutableCreate: true`, and uses `makeLatest: false` — so the GitHub `Latest` pointer must be moved manually after release (as done for `v1.0.5.0`). See `specs/github-autoupdate/spec.md` for the corrected contract.

## Goals / Non-Goals

**Goals:**

- Make ASF update checks resolve releases from the real repository.
- Ship the fix as `1.0.6.0` / `v1.0.6.0` with a published release marked `Latest`.
- Keep all repo references (code, tests, docs, package metadata) consistent.

**Non-Goals:**

- Changing command behavior, workflows, tag format, or versioning convention.
- Renaming the `Authors`/`Company` identity strings.

## Decisions

### Fix the owner string, nothing else in the update path

Change only the `RepositoryName` literal. The surrounding `GetTargetReleaseURL` override and tag-parsing logic are correct and covered by `ASFPlusUpdateTests` — no reason to touch them. Alternative of reworking the update implementation rejected as scope creep.

### Bump third segment to 1.0.6.0

Requested version, consistent with the repo's per-release third-segment convention. The bump commit must precede the tag so the tagged DLL reports `1.0.6.0` (same constraint as the `1.0.5.0` release).

### Override package URLs explicitly, keep Authors/Company

`PackageProjectUrl`/`RepositoryUrl` derive from `$(Company)` = `candelacode`, producing dead links. Override those two properties to `github.com/jcarloscandela/ASFPlus` but leave `Authors`/`Company` (and therefore `Copyright`) untouched — renaming the publisher identity is a separate decision with NuGet-authorship implications. Alternative of changing `Company` to `jcarloscandela` rejected for that reason.

### Push commit → verify CI → push tag → mark Latest

Same proven sequence as `v1.0.5.0`: the non-tag build validates first (immutable releases can't be re-created), then the tag triggers the release job, then `gh release edit --latest` moves the `Latest` pointer so stable-channel checks see `v1.0.6.0`.

## Risks / Trade-offs

- [Installs on ≤1.0.5.0 can never self-heal] → They query the nonexistent repo; operators must manually install `v1.0.6.0` once. Call this out in the release notes/operator comms.
- [Immutable release from a bad build] → Mitigation: local build + test run and green CI before tagging; fallback is delete tag + release and re-tag.
- [A stale `candelacode` reference is missed] → Mitigation: repo-wide grep for `candelacode` after the edits; remaining hits must be justifiable (e.g., `Authors`/`Company` identity, archived planning docs).

## Migration Plan

1. Apply code/test/docs/metadata edits, bump `<Version>` to `1.0.6.0`, verify build + full test suite, commit, push; confirm CI green.
2. Tag `v1.0.6.0`, push tag; `publish.yml` creates release `ASFPlus v1.0.6.0`.
3. Verify `ASFPlus.zip` (DLL at root, version `1.0.6.0`), SHA512SUMS, and move the `Latest` pointer to `v1.0.6.0`.
4. Verify `/releases/latest` resolves `v1.0.6.0`; operators on old versions install manually once.
5. Rollback: delete tag + release, revert commits; after client uptake, roll forward with a newer version instead.
