# Profile Privacy Specification

## Purpose

Defines the plugin commands that set a bot's Steam Inventory and Game Details privacy to Public or Private so operators can inspect bot inventories on the Steam Community website.

## Requirements

### Requirement: Set Inventory privacy command
The system SHALL respond to the `SETINVPRIVACY`/`INVPRIVACY` command sent to a bot with a target bot name and a `public` or `private` value, setting the target bot's Steam Inventory privacy setting to the requested value while leaving all other privacy settings unchanged.

#### Scenario: Set inventory public
- **WHEN** a user with Master access sends `SETINVPRIVACY bot1 public`
- **AND** `bot1` is connected and logged on
- **THEN** the plugin sets `bot1`'s Inventory privacy to Public
- **AND** leaves all other privacy settings unchanged
- **AND** responds indicating the inventory privacy was changed successfully

#### Scenario: Set inventory private
- **WHEN** a user with Master access sends `SETINVPRIVACY bot1 private`
- **AND** `bot1` is connected and logged on
- **THEN** the plugin sets `bot1`'s Inventory privacy to Private
- **AND** responds indicating the inventory privacy was changed successfully

#### Scenario: Target bot is not connected
- **WHEN** the `SETINVPRIVACY` command targets a bot that is not connected and logged on
- **THEN** the plugin responds that the target bot is not connected
- **AND** does not attempt to change any privacy setting

#### Scenario: Insufficient access
- **WHEN** a user without Master access sends `SETINVPRIVACY`
- **THEN** the plugin does not execute the change
- **AND** ASF rejects the command as unauthorized

#### Scenario: Invalid privacy value
- **WHEN** a user with Master access sends `SETINVPRIVACY bot1` with a value other than `public` or `private` (e.g. `friends`, empty)
- **THEN** the plugin responds with an error or usage message
- **AND** changes no privacy setting

### Requirement: Set Game Details privacy command
The system SHALL respond to the `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY` command sent to a bot with a target bot name and a `public` or `private` value, setting the target bot's Steam Game Details (owned games) privacy setting to the requested value while leaving all other privacy settings unchanged.

#### Scenario: Set game details public
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 public`
- **AND** `bot1` is connected and logged on
- **AND** Steam returns a supported settings response containing the current privacy values
- **THEN** the plugin sets `bot1`'s Game Details privacy to Public
- **AND** leaves all other privacy settings unchanged except for any required Profile privacy increase
- **AND** responds indicating the game details privacy was changed successfully

#### Scenario: Set game details private
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 private`
- **AND** `bot1` is connected and logged on
- **AND** Steam returns a supported settings response containing the current privacy values
- **THEN** the plugin sets `bot1`'s Game Details privacy to Private
- **AND** responds indicating the game details privacy was changed successfully

#### Scenario: Target bot is not connected
- **WHEN** the `SETGAMEDETAILSPRIVACY` command targets a bot that is not connected and logged on
- **THEN** the plugin responds that the target bot is not connected
- **AND** does not attempt to change any privacy setting

#### Scenario: Insufficient access
- **WHEN** a user without Master access sends `SETGAMEDETAILSPRIVACY`
- **THEN** the plugin does not execute the change
- **AND** ASF rejects the command as unauthorized

#### Scenario: Invalid privacy value
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1` with a value other than `public` or `private`
- **THEN** the plugin responds with an error or usage message
- **AND** changes no privacy setting

#### Scenario: Steam rejects the privacy change
- **WHEN** the current settings are read successfully but Steam rejects the submitted change
- **THEN** the plugin responds that changing Game Details privacy failed
- **AND** does not report success

#### Scenario: Public game details requires a public profile
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 public`
- **AND** `bot1`'s current Profile privacy is Private or Friends Only
- **THEN** the plugin sets `bot1`'s Profile privacy to Public
- **AND** sets `bot1`'s Game Details privacy to Public

#### Scenario: Private game details does not lower profile privacy
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 private`
- **AND** `bot1`'s current Profile privacy is Public
- **THEN** the plugin sets `bot1`'s Game Details privacy to Private
- **AND** does not change `bot1`'s Profile privacy

### Requirement: Game Details settings read fail-closed
The command SHALL accept the current supported representations of Steam's settings response. If the current settings cannot be reliably obtained or interpreted, the system SHALL fail closed, report that the current settings could not be read, and SHALL NOT submit a privacy change.

#### Scenario: Current settings response uses a supported representation
- **WHEN** the command reads current settings represented by the supported Steam form, including selected options or checked inputs
- **THEN** the system interprets all required privacy values and comment permission correctly
- **AND** submits the requested change without overwriting unrelated values

#### Scenario: Current settings cannot be read
- **WHEN** Steam's settings request fails, returns no usable content, or omits or changes a required value beyond the supported representations
- **THEN** the plugin responds that it failed to read current privacy settings
- **AND** does not submit a privacy change

### Requirement: Preserve other privacy settings
When the Inventory or Game Details privacy is changed, the system SHALL NOT alter any other Steam privacy setting (Profile, Playtime, Friends List, Inventory Gifts, or comment permission).

#### Scenario: Only the targeted setting changes
- **WHEN** the plugin changes the Inventory privacy of a bot whose other settings are not at the requested value
- **THEN** the other privacy settings keep their previous values after the change

### Requirement: Auto-raise profile privacy
Steam requires a child privacy setting to be no more public than its parent. When the requested Inventory or Game Details value is more public than the bot's current Profile privacy, the system SHALL also raise the Profile privacy to the requested value so the change succeeds.

#### Scenario: Inventory public while profile private
- **WHEN** a user with Master access sends `SETINVPRIVACY bot1 public`
- **AND** `bot1`'s current Profile privacy is Private
- **THEN** the plugin sets `bot1`'s Profile privacy to Public
- **AND** sets `bot1`'s Inventory privacy to Public

#### Scenario: Requested value is no more public than the profile
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 private`
- **AND** `bot1`'s current Profile privacy is Public
- **THEN** the plugin sets `bot1`'s Game Details privacy to Private
- **AND** does not change `bot1`'s Profile privacy

### Requirement: Report command outcome
The system SHALL report the outcome of both privacy commands to the user who invoked them. A read failure or rejected Game Details change SHALL never be reported as success.

#### Scenario: Successful change reported
- **WHEN** the privacy change request succeeds
- **THEN** the plugin responds indicating success for the targeted setting and bot

#### Scenario: Failed change reported
- **WHEN** the privacy change request fails (network error or Steam rejects the request)
- **THEN** the plugin responds indicating the change failed
- **AND** does not report success

#### Scenario: Current settings could not be read
- **WHEN** the plugin cannot fetch or reliably interpret the bot's current privacy settings
- **THEN** the plugin responds with an error indicating the request failed
- **AND** does not report success
- **AND** changes no privacy setting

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
