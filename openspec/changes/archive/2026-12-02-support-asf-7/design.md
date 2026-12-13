# Design

## Context

See proposal.md — Why. Current state: `ASFPlus/ASFPlus.cs` implements
`IASF, IBot, IBotConnection, IBotCommand, IGitHubPluginUpdates, IBotModules, IBotTradeOfferResults`
with trailing `CancellationToken` on async members. Submodule is pinned at ASF `7.0.0.9`
(target: `7.0.0.11`, the current stable release candidate).
Upstream V7 (`7.0.0.0`–`7.0.0.11`) renamed
`IBotCommand2` → `IBotCommand`, extracted public enums to standalone definitions,
removed obsolete APIs, and added trailing `CancellationToken` to async members.
Verified via the GitHub compare API that `7.0.0.9`→`7.0.0.11` touches no
`Plugins/Interfaces` files: only version bumps, flags, translations, `ASF-ui`/wiki
digests, `AngleSharp`/`Scalar.AspNetCore` bumps, a `GlobalDatabase` skip-save fix,
and a `TrimmerRoots.xml` reorganization (Fix #3642, `ExportAttribute` root preserved).

## Goals / Non-Goals

**Goals:**
- Single codebase compiling against ASF 7 with no obsolete-API uses.
- Smooth auto-update for existing 6.x users via dual release assets.

**Non-Goals:**
- New plugin features; backporting V7 features to a 6.x branch beyond the V6 zip.

## Decisions

- **Track ASF 7 stable, pin `7.0.0.11`.** Migration was built against
  `7.0.0.9`; `7.0.0.11` adds no API churn (verified zero interface changes),
  so the pin advances to `7.0.0.11` with re-validation. Upstream marked
  `7.0.0.11` stable on 2026-11-29, so no further GA tag is awaited.
  Alternative (wait for GA): no longer applicable.
- **One branch, two build outputs (V6/V7 zips).** Keep `main` on ASF 7 and produce
  the V6 zip from a maintenance point only if a V6-only fix is needed; the common
  case is both zips built from the same commit with different ASF references.
  Alternative (long-lived `v6` branch): more maintenance overhead, rejected unless
  6.x needs fixes after migration.
- **Adopt new interface names directly, no shims.** Rename `IBotCommand2` usages to
  `IBotCommand` (same for trade-offer interfaces) and add `CancellationToken`
  parameters; shims would only prolong the breakage surface.
- **Follow ASF-PluginTemplate for .NET 11 retarget.** Mirror the upstream template
  commit for V7 rather than inventing project-file changes.

## Risks / Trade-offs

- [Pre-release API churn] → Re-validate against each `7.0.0.x` tag; pin exact tag in submodule.
- [.NET 11 SDK required for builds/CI] → Update CI images and document SDK requirement; local builds need the .NET 11 SDK.
- [Users on old ASF jumping versions] → Dual-zip layout lets each ASF family resolve its own asset; verify `GetTargetReleaseURL` override still strips the `v` prefix under V7.
- [Removed obsolete APIs used indirectly] → Compile against V7 early; audit warnings-as-errors for `Obsolete` before final pin.

## Migration Plan

1. Migrate code against latest V7 pre-release; CI builds both zips.
2. Validate: build + full test suite green on V7; smoke-test auto-update resolution for 6.x and 7.x clients.
3. On ASF 7 `7.0.0.11` (now stable): submodule already advanced to the `7.0.0.11` tag; rebuild, publish stable release with both assets, bump ASFPlus version.
4. Rollback: re-pin submodule to `6.3.11.7` and republish single-asset release (code changes are additive signatures, revert is mechanical).

## Open Questions

- None blocking. `7.0.0.11` was marked stable upstream on 2026-11-29 (`prerelease: false` via the GitHub API); the approach does not change.
