## MODIFIED Requirements

### Requirement: Get all bots status
The system SHALL return the status of all configured bots.

#### Scenario: List bots with status
- **WHEN** a GET request is made to `/Api/BotManager/Status`
- **THEN** the system returns 200 OK with JSON response
- **AND** response contains `result` object with `enabled` and `disabled` arrays
- **AND** each array contains bot names as strings (case-insensitive matching)
- **AND** bots are sorted alphabetically (case-insensitive)

#### Scenario: No bots configured
- **WHEN** a GET request is made to `/Api/BotManager/Status`
- **THEN** the system returns 200 OK with empty arrays for both enabled and disabled

#### Scenario: Config directory does not exist
- **WHEN** a GET request is made to `/Api/BotManager/Status`
- **AND** the ASF `config` directory does not exist
- **THEN** the system returns 200 OK with empty arrays for both enabled and disabled
- **AND** does not throw a directory-not-found error

#### Scenario: Internal error
- **WHEN** an unexpected error occurs while processing the request
- **THEN** the system returns 500 Internal Server Error with error message
