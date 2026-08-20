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
- **THEN** the plugin sets `bot1`'s Game Details privacy to Public
- **AND** leaves all other privacy settings unchanged
- **AND** responds indicating the game details privacy was changed successfully

#### Scenario: Set game details private
- **WHEN** a user with Master access sends `SETGAMEDETAILSPRIVACY bot1 private`
- **AND** `bot1` is connected and logged on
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
The system SHALL report the outcome of both privacy commands to the user who invoked them.

#### Scenario: Successful change reported
- **WHEN** the privacy change request succeeds
- **THEN** the plugin responds indicating success for the targeted setting and bot

#### Scenario: Failed change reported
- **WHEN** the privacy change request fails (network error or Steam rejects the request)
- **THEN** the plugin responds indicating the change failed
- **AND** does not report success

#### Scenario: Current settings could not be read
- **WHEN** the plugin cannot fetch the bot's current privacy settings page (network failure)
- **THEN** the plugin responds with an error indicating the request failed
- **AND** changes no privacy setting