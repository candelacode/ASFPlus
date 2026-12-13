# AGENTS.md

## Scope

ASFPlus is a C#/.NET ArchiSteamFarm plugin (bot management + CS item inventory
forwarding). These rules apply to this repository. `ArchiSteamFarm/` is a git
submodule with its own `AGENTS.md`: do not edit submodule internals.

## Working Method

- Check `git status` and existing changes before searching or editing.
- Keep changes small and coherent; preserve public IPC APIs, plugin
  interfaces, JSON/config formats, and command syntax unless the task
  explicitly changes them.
- Reuse existing helpers, patterns, interfaces, tests, and serialization code.
- Do not commit, push, reset, or create/restore changelists unless explicitly
  requested.
- Prefer targeted builds/tests; run the full suite before finishing work that
  touches code.

## Changelog (mandatory)

Every version bump, modification, or fix MUST update `CHANGELOG.md`:

- Format follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/):
  `## [X.Y.Z] - YYYY-MM-DD` with `### Added/Changed/Deprecated/Removed/Fixed/Security`
  sections and compare links at the bottom. There is NO `[Unreleased]` section:
  this repo works on a single `main` branch and every version bump is published,
  so each release gets its section directly.
- The `Version` in `Directory.Build.props`, the git tag (`vX.Y.Z`), and the
  `CHANGELOG.md` entry MUST match.
- GitHub releases MUST reflect the changelog: the release body for `vX.Y.Z`
  contains that version's changelog section. `.github/RELEASE_TEMPLATE.md`
  points at `CHANGELOG.md`; when backfilling or fixing a published release,
  update its body via the releases API.
- Any change that affects `README.md`, and anything newly added, MUST update
  both `CHANGELOG.md` and `README.md` with the relevant information: user-facing
  behavior goes in both (concise entry in the changelog, full documentation in
  the README); internal-only changes go in the changelog alone.
- Never break these rules silently: if a change ships without the required
  entries, say so explicitly and why.

## Builds and Tests

Environment: .NET SDK 11, `net11.0`.

```sh
dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo
dotnet test ASFPlus.Tests -c Release --no-build --nologo
```

Documentation-only changes need no build.

## Sources of Truth

- `Directory.Build.props`: plugin version (4-part).
- `.github/workflows/publish.yml`: tag push builds `-V7`/`-V6` zips + GitHub release.
- `openspec/`: planning specs and archived changes.
- `ASFPlus/ASFPlus.cs`: `RepositoryName` must stay `candelacode/ASFPlus` so
  ASF auto-update resolves this repo.
