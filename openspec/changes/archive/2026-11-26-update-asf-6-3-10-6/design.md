# Design

## Context

See proposal.md for motivation and scope. The ASF source is a git submodule on the `6.3.10.6` branch, currently pinned at ASF 6.3.7.0. `ASFPlus.csproj` references that source project, and the test project references both ASFPlus and ASF. The release note calls out a breaking `Trading.GetInventorySets()` signature; the plugin's own source currently does not call the listed trading APIs.

## Goals / Non-Goals

**Goals:**
- Pin the submodule to the upstream commit corresponding to ASF 6.3.10.6.
- Keep the plugin and tests compiling against that exact ASF API surface.
- Preserve the submodule pin as a reproducible commit, not a floating branch reference.

**Non-Goals:**
- Reimplement ASF core release-note features inside ASFPlus.
- Change ASFPlus's user-facing behavior unless compilation or tests identify a necessary compatibility correction.
- Update to an ASF version newer than 6.3.10.6.

## Decisions

- **Use the upstream 6.3.10.6 release commit.** The branch configured in `.gitmodules` identifies the intended upstream line, but the repository must record a concrete commit for reproducible builds. Confirm the selected commit corresponds to the requested release rather than merely taking a moving branch head. Alternatives considered: leave the existing 6.3.7.0 pin (does not consume the requested fixes) or track a branch dynamically (non-reproducible).
- **Treat ASFPlus as an ASF plugin consumer.** Advance the submodule first, then inspect compiler failures and direct calls in ASFPlus and its tests. Migrate only usages that are actually affected, preferring the replacement APIs documented by ASF (for example, `GetRequiredHandler<T>()` instead of obsolete `GetHandler<T>()`). Do not duplicate upstream trading bulletproofing in plugin code. Alternatives considered: bulk-rewrite all APIs mentioned in the release notes (unnecessary because ASFPlus currently has no direct usages) or alter unrelated plugin behavior.
- **Validate with the existing projects.** Build ASFPlus and run `ASFPlus.Tests` against the updated submodule; address failures caused by the API update before considering the dependency bump complete.

## Risks / Trade-offs

- [An upstream API or behavior change exposes a latent compatibility issue] → Review compiler/test failures and the affected call sites; make the smallest compatible change and add or update targeted tests.
- [The selected branch head is newer than the requested release] → Verify the commit's release version before recording the submodule pointer.
- [ASF upstream may require its own restore/build prerequisites] → Use the repository's existing .NET SDK/build configuration and report any external prerequisite that prevents validation.

## Migration Plan

1. Resolve and verify the upstream ASF 6.3.10.6 commit, then update the `ArchiSteamFarm` submodule pointer.
2. Review API differences relevant to ASFPlus, apply only necessary compatibility edits, and build the plugin.
3. Run the ASFPlus test suite and review the final submodule/code diff.

Rollback by restoring the submodule pointer to the prior commit `a8996a1f0689510a8c4e1f6744e5d08b2d6ac5b2` and reverting any compatibility edits made specifically for this update.
