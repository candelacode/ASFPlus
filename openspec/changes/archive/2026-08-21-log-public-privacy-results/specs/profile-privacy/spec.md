## ADDED Requirements

### Requirement: Log public privacy outcomes
The system SHALL write an info-level operator-console log for every attempt to set a bot's Inventory or Game Details privacy to Public. The log SHALL identify the target bot, privacy setting, requested Public value, and outcome. Failed attempts SHALL be logged at the same info level with a failure outcome, while private privacy operations SHALL not be represented as public-privacy outcomes.

#### Scenario: Public Inventory change succeeds
- **WHEN** a connected bot's Inventory privacy is successfully changed to Public
- **THEN** the system writes an info-level console log identifying the bot and Inventory setting
- **AND** the log identifies the outcome as successful

#### Scenario: Public Game Details change succeeds
- **WHEN** a connected bot's Game Details privacy is successfully changed to Public
- **THEN** the system writes an info-level console log identifying the bot and Game Details setting
- **AND** the log identifies the outcome as successful

#### Scenario: Public privacy read fails
- **WHEN** a request to set a bot's Inventory or Game Details privacy to Public cannot read the current privacy settings
- **THEN** the system writes an info-level console log identifying the bot, setting, and read failure outcome
- **AND** the existing user-facing read-failure response is preserved

#### Scenario: Public privacy change fails
- **WHEN** a request to set a bot's Inventory or Game Details privacy to Public is rejected or cannot be applied after reading current settings
- **THEN** the system writes an info-level console log identifying the bot, setting, and change failure outcome
- **AND** the existing user-facing change-failure response is preserved

#### Scenario: Public privacy target is unavailable
- **WHEN** a request to set a bot's Inventory or Game Details privacy to Public targets a bot that is not connected and logged on
- **THEN** the system writes an info-level console log identifying the bot, setting, and unavailable-target outcome
- **AND** the system does not attempt a privacy change

#### Scenario: Private privacy change does not produce a public outcome log
- **WHEN** a bot's Inventory or Game Details privacy is requested to be Private
- **THEN** the system does not write a log entry describing the operation as a public-privacy outcome
