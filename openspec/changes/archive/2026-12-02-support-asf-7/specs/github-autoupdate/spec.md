# Spec Delta

## MODIFIED Requirements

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
