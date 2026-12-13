# Spec Delta

## MODIFIED Requirements

### Requirement: Config status is resolved in the active ASF directory
The plugin SHALL expose `POST /Api/BotConfig/Status` to resolve the config state of every requested bot name against the active ASF config directory. Matching SHALL be case-insensitive, and the response SHALL NOT include any filesystem path.

#### Scenario: Batch status resolves every requested bot
- **WHEN** the request contains multiple bot names with JSON, ZIP, or no config files
- **THEN** the response contains `Configured`, `Zipped`, or `NotConfigured` for every requested name
- **AND** a JSON config takes precedence when both JSON and ZIP files exist

#### Scenario: Missing or unreadable directory
- **WHEN** the active config directory is missing or unreadable
- **THEN** every requested bot is reported as `NotConfigured`
- **AND** the request does not fail with a filesystem exception

#### Scenario: Response carries no filesystem path
- **WHEN** a status request succeeds for any bot set
- **THEN** the response contains only per-bot statuses
- **AND** it contains no absolute or relative directory path, drive letter, or server-local file location
