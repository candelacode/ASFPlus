## MODIFIED Requirements

### Requirement: Set Game Details privacy command
The system SHALL respond to the `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY` command sent to a bot with a target bot name and a `public` or `private` value, setting the target bot's Steam Game Details (owned games) privacy setting to the requested value while leaving all other privacy settings unchanged. The command SHALL accept the current supported representations of Steam's settings response. If the current settings cannot be reliably obtained or interpreted, the system SHALL fail closed, report that the current settings could not be read, and SHALL NOT submit a privacy change.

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

#### Scenario: Current settings response uses a supported representation
- **WHEN** the command reads current settings represented by the supported Steam form, including selected options or checked inputs
- **THEN** the system interprets all required privacy values and comment permission correctly
- **AND** submits the requested change without overwriting unrelated values

#### Scenario: Current settings cannot be read
- **WHEN** Steam's settings request fails, returns no usable content, or omits or changes a required value beyond the supported representations
- **THEN** the plugin responds that it failed to read current privacy settings
- **AND** does not submit a privacy change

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

### Requirement: Report command outcome
The system SHALL report the outcome of the Game Details privacy command to the user who invoked it. A read failure or rejected change SHALL never be reported as success.

#### Scenario: Successful change reported
- **WHEN** the Game Details privacy change request succeeds
- **THEN** the plugin responds indicating success for the Game Details setting and bot

#### Scenario: Current settings could not be read
- **WHEN** the plugin cannot fetch or reliably interpret the bot's current privacy settings
- **THEN** the plugin responds with an error indicating the request failed
- **AND** does not report success
- **AND** changes no privacy setting

#### Scenario: Failed change reported
- **WHEN** the Game Details privacy change request fails because of a network failure or Steam rejection
- **THEN** the plugin responds indicating the change failed
- **AND** does not report success
