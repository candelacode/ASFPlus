## MODIFIED Requirements

### Requirement: Plugin binary version matches tag
The DLL produced from a tagged commit SHALL present a `Version` matching the tag (e.g., `1.0.5.0` for tag `v1.0.5.0`).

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
