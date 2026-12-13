# GitHub Autoupdate Specification

## Purpose

Defines GitHub-based automatic plugin updates for the merged plugin, including repository declaration, version matching, and release artifact layout.

## Requirements

### Requirement: Declare repository for updates
The plugin SHALL implement `IGitHubPluginUpdates` and declare its `RepositoryName` so ASF can locate the GitHub repository for update checks.

#### Scenario: Plugin declares RepositoryName
- **WHEN** ASF inspects the plugin at startup
- **THEN** `RepositoryName` returns `"candelacode/ASFPlus"`
- **AND** ASF recognizes the plugin as supporting GitHub-based updates

#### Scenario: Update check reaches the real repository
- **WHEN** ASF checks for a plugin update against `RepositoryName`
- **THEN** the request targets `https://api.github.com/repos/candelacode/ASFPlus/releases/latest`
- **AND** the check resolves the latest release instead of failing with `NotFound`

### Requirement: Version matches assembly version
The plugin's `Version` property SHALL return the assembly version, which MUST match the GitHub release tag used for publishing updates.

#### Scenario: Version is derived from assembly
- **WHEN** ASF queries the plugin's `Version` property
- **THEN** it returns `typeof(ASFPlus).Assembly.GetName().Version`
- **AND** the value matches the `<Version>` in `Directory.Build.props`

### Requirement: Release artifact is a zip file
Each GitHub release SHALL include versioned `.zip` files named `ASFPlus-V6.zip` (for ASF 6.x users) and `ASFPlus-V7.zip` (for ASF 7.x users), each containing the compiled plugin DLL built against the matching ASF major version in the root directory.

#### Scenario: Zip contains plugin DLL at root
- **WHEN** a release is created via CI
- **THEN** the release assets `ASFPlus-V6.zip` and `ASFPlus-V7.zip` are attached
- **AND** each zip contains `ASFPlus.dll` in its root directory

#### Scenario: No zip means no update
- **WHEN** a release exists but has no zip asset matching the running ASF major version
- **THEN** ASF resolves that no update is available for that release

#### Scenario: ASF 6 client picks V6 asset
- **WHEN** ASF 6.x checks for a plugin update
- **THEN** it resolves `ASFPlus-V6.zip` and ignores `ASFPlus-V7.zip`

#### Scenario: ASF 7 client picks V7 asset
- **WHEN** ASF 7.x checks for a plugin update
- **THEN** it resolves `ASFPlus-V7.zip` and ignores `ASFPlus-V6.zip`

### Requirement: Tags parse to plugin version
Release tags SHALL be in a format parsable to a `System.Version` (e.g., `v1.0.0.0` where the `v` prefix is stripped, yielding `1.0.0.0`). The plugin SHALL perform the `v`/`V` prefix stripping itself in its overridden `GetTargetReleaseURL`, because the default `IGitHubPluginUpdates` implementation in the bundled ASF build does not handle the `v` prefix and would otherwise throw `FormatException`.

#### Scenario: Tag formatted as vX.Y.Z.W
- **WHEN** a tag `v1.2.3.4` is created on GitHub
- **THEN** the plugin strips the leading `v` and parses the version as `1.2.3.4`
- **AND** compares it against the plugin's `Version` property

#### Scenario: Tag without v prefix still works
- **WHEN** a tag `1.2.3.4` (no `v` prefix) is created on GitHub
- **THEN** the plugin parses the version as `1.2.3.4` without modification
- **AND** compares it against the plugin's `Version` property

### Requirement: Plugin binary version matches tag
The DLL produced from a tagged commit SHALL present a `Version` matching the tag (e.g., `1.0.6.0` for tag `v1.0.6.0`).

#### Scenario: Built from v1.0.1.0 tag
- **WHEN** CI builds from tag `v1.0.1.0`
- **THEN** `ASFPlus.dll` reports `Version` as `1.0.1.0`
- **AND** ASF can successfully update from a previous version

#### Scenario: Built from v1.0.5.0 tag
- **WHEN** CI builds from tag `v1.0.5.0`
- **THEN** `ASFPlus.dll` reports `Version` as `1.0.5.0`
- **AND** ASF can successfully update from any previous version (including `1.0.4.0`)

#### Scenario: Tagged build contains unreleased friend-invite changes
- **WHEN** CI builds from tag `v1.0.5.0` placed on top of the `ADDFRIEND` commit
- **THEN** the released `ASFPlus.zip` contains the friend-invite command and the ASF 6.3.9.6 reference
- **AND** clients updating from `v1.0.4.0` receive the new command

#### Scenario: Built from v1.0.6.0 tag
- **WHEN** CI builds from tag `v1.0.6.0`
- **THEN** `ASFPlus.dll` reports `Version` as `1.0.6.0`
- **AND** ASF can successfully update from any previous version (including `1.0.5.0`)

#### Scenario: Built from v1.0.7.0 tag
- **WHEN** CI builds from tag `v1.0.7.0`
- **THEN** `ASFPlus.dll` reports `Version` as `1.0.7.0`
- **AND** the released `ASFPlus.zip` contains the bot-name-first craft command
- **AND** ASF can successfully update from any previous version (including `1.0.6.0`)
