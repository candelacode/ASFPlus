# Design

## Context

See proposal.md for motivation and scope. `ASFPlus.csproj` and `ASFPlus.Tests.csproj` reference the ASF source project in the `ArchiSteamFarm` submodule. The current checkout is ASF 6.3.7.0. Although `.gitmodules` stores the ASF release version in a key named `branch`, `.github/workflows/bump-asf-reference.yml` reads that value as a numeric version for release comparisons; it is not a request to check out a same-named remote branch. A source search found no ASFPlus calls to the plugin APIs listed in the changelog.

## Goals / Non-Goals

**Goals:**
- Pin the submodule to the exact upstream 6.3.11.7 release-tag commit.
- Keep the ASF release-version marker numeric and aligned with the selected release so the repository's automated version comparison remains valid.
- Verify the ASFPlus plugin and tests against the selected ASF API surface.

**Non-Goals:**
- Reimplementing ASF core features or trading hardening in ASFPlus.
- Proactively changing plugin behavior or migrating unrelated APIs.
- Claiming this pre-release is equivalent to a later stable ASF release.

## Decisions

- **Pin the exact 6.3.11.7 tag commit and set `.gitmodules`'s version marker to `6.3.11.7`.** The submodule gitlink records the exact source commit. Separately, the bump workflow compares the `branch` value numerically with ASF releases, so setting it to `main` would break `dpkg --compare-versions`. Upstream publishes this version as a tag, not a version-named branch. Alternative: leave the marker at 6.3.10.6 (stale) or set it to `main` (not numeric).
- **Treat ASFPlus as a consumer of the upstream API.** Review compile diagnostics and call sites after moving the submodule; migrate only usages that are actually incompatible. The listed trade APIs are not directly used by ASFPlus, so do not copy ASF's internal hardening into plugin code. Alternative: rewrite code preemptively for APIs that ASFPlus does not call, which adds unnecessary risk.
- **Keep the change at dependency-integration scope.** Existing project specs cover ASFPlus plugin behavior and development documentation, not the upstream ASF release contract. No ASFPlus behavior requirements change here, so specs are intentionally skipped rather than duplicating ASF's own release notes.
- **Validate the pre-release with both projects.** Build ASFPlus and run its tests against the same submodule checkout so test results reflect the API and runtime source being pinned.

## Risks / Trade-offs

- [The selected upstream version is a pre-release and may contain regressions] → Keep the version explicit in the change and run the full ASFPlus test suite; do not imply stable-release support.
- [The upstream API change reveals an indirect incompatibility] → Use compiler diagnostics and targeted tests to identify and fix only affected plugin call sites.
- [The stable-only bump workflow compares against a pre-release version marker] → Keep the marker numeric and explicit; because it is ahead of the current stable release, the workflow will not downgrade it and will update it only when a numerically newer stable release appears.

## Migration Plan

1. Resolve tag `6.3.11.7` to its upstream commit, update the submodule checkout, and set the numeric ASF release-version marker to `6.3.11.7`.
2. Review API compatibility and make narrowly scoped ASFPlus changes only if required.
3. Build ASFPlus, run `ASFPlus.Tests`, and inspect the superproject and submodule diffs.

Rollback by restoring the prior submodule commit `a8996a1f0689510a8c4e1f6744e5d08b2d6ac5b2` and reverting the corresponding `.gitmodules` or plugin compatibility changes.
