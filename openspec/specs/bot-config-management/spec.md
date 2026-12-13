# Bot Config Management Specification

## Purpose

Provides authenticated ASF IPC operations for managing bot config files in the active ASF config directory, so SteamTools and other callers do not need direct filesystem access.

## Requirements

### Requirement: Config templates are listed through ASF IPC

The plugin SHALL expose `GET /Api/BotConfig/Templates` to list bot JSON configs as templates. The result SHALL exclude the global `ASF.json` file and be sorted alphabetically without case sensitivity.

#### Scenario: Templates are listed
- **WHEN** the template endpoint is requested
- **AND** bot JSON configs exist in the active ASF config directory
- **THEN** the response contains the bot names and template data needed by the existing create-config flow in alphabetical order

#### Scenario: Global config is excluded
- **WHEN** the active config directory contains `ASF.json` and bot JSON configs
- **THEN** `ASF.json` is not returned as a bot template

#### Scenario: Config directory is unavailable
- **WHEN** the template endpoint cannot read the active config directory
- **THEN** it returns an empty template list without exposing a filesystem exception

### Requirement: Bot configs are created through ASF IPC

The plugin SHALL expose `POST /Api/BotConfig/Create` to create a bot config from a named template. It SHALL validate inputs and conflicts, build only the supported config properties, and write the file in ASF's active config directory.

#### Scenario: Create config from template
- **WHEN** a valid bot name, password, and existing template are supplied
- **THEN** the plugin writes the same supported config properties and defaults as the existing SteamTools flow
- **AND** the new config is written under ASF's active config directory

#### Scenario: Existing JSON or ZIP config conflicts
- **WHEN** the target bot already has a JSON or ZIP config
- **THEN** the endpoint returns a conflict result
- **AND** it does not overwrite or modify either file

#### Scenario: Invalid input or missing template
- **WHEN** the bot name, password, or template is invalid or missing
- **THEN** the endpoint returns a validation result
- **AND** it does not write a config file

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

### Requirement: Level-up config inspection is performed by the plugin

The plugin SHALL expose `POST /Api/BotConfig/LevelUp/Inspect` to verify that a bot config exists and contains valid JSON, and to return the current `SendCSItems` state needed by the level-up workflow without returning the complete config contents.

#### Scenario: Valid config is inspected
- **WHEN** a bot has a readable, valid JSON config
- **THEN** the response reports that the config is available and valid
- **AND** reports whether `SendCSItems` is absent or contains a boolean value

#### Scenario: Missing, unreadable, or malformed config
- **WHEN** a bot config does not exist, cannot be read, or is malformed JSON
- **THEN** the response reports a safe, actionable failure result
- **AND** it does not include config contents or credentials

### Requirement: Level-up preference updates preserve unrelated properties

The plugin SHALL expose `PUT /Api/BotConfig/LevelUp/Preferences` to apply the supported level-up and baseline preference updates to one bot config. The operation SHALL preserve unrelated properties and retain the existing absent-versus-present behavior for optional properties.

#### Scenario: Flip or restore preferences
- **WHEN** a valid preference update is requested
- **THEN** the requested farming, trading, `SendCSItems`, and lootable-type changes are applied
- **AND** all unrelated config properties are preserved

#### Scenario: Optional values are omitted
- **WHEN** an optional preference is omitted from an update
- **THEN** its existing property follows the current level-up semantics: unchanged for omitted `SendCSItems` or lootable types, and removed for omitted trading preferences

#### Scenario: Update is already applied
- **WHEN** the config already matches the requested preference values
- **THEN** the operation succeeds without rewriting the config

#### Scenario: Invalid config or write failure
- **WHEN** the bot config is malformed or cannot be written
- **THEN** the operation returns a safe failure result and does not report success

### Requirement: Config endpoints require ASF IPC authentication

All bot-config endpoints SHALL use ASF's existing IPC authentication and SHALL reject unauthenticated requests.

#### Scenario: Unauthenticated config request
- **WHEN** a request to a bot-config endpoint omits or supplies an invalid ASF IPC credential
- **THEN** ASF rejects the request before config data is returned or changed

### Requirement: Existing BotManager endpoints remain compatible

Adding bot-config endpoints SHALL NOT change the routes, request or response shapes, or behavior of the existing `/Api/BotManager` endpoints.

#### Scenario: Existing caller manages bot state
- **WHEN** a caller uses an existing `/Api/BotManager` endpoint
- **THEN** its behavior and response contract remain unchanged
