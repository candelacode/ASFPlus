# Spec Delta

## MODIFIED Requirements

### Requirement: Send trade notification to master account
When CS items are detected in a bot's inventory by any supported mechanism (trade results processing or bot startup scan), the system SHALL send a trade offer containing the tradable CS items to the configured master account - but only when the bot's `SendCSItems` config is explicitly set to `true`. Items explicitly reported as non-tradable SHALL be excluded from the offer and logged. When the property is absent, forwarding is off and no config-related log line is emitted.

#### Scenario: Send trade offer with CS items
- **WHEN** CS items are detected in a bot's inventory by any supported mechanism
- **AND** the bot's `SendCSItems` configuration is `true`
- **AND** all detected items are tradable
- **THEN** the system creates a trade offer from the bot to the master account
- **AND** includes all detected CS items in the trade offer
- **AND** sends the trade offer via `Bot.Actions.SendInventory()`

#### Scenario: Non-tradable items are excluded and logged
- **WHEN** detected CS items include items explicitly reported as non-tradable
- **AND** the bot's `SendCSItems` configuration is `true`
- **THEN** the system excludes the non-tradable items from the trade offer
- **AND** sends the remaining tradable items via `Bot.Actions.SendInventory()`
- **AND** logs how many items were excluded as non-tradable

#### Scenario: No tradable items to forward
- **WHEN** none of the detected CS items is tradable
- **THEN** the system SHALL NOT send a trade offer
- **AND** logs that all detected items were excluded as non-tradable

#### Scenario: sendcsitems absent - no forwarding, no log
- **WHEN** CS items are detected in a bot's inventory by any supported mechanism
- **AND** the bot's config does not contain `"SendCSItems"`
- **THEN** the system SHALL NOT send a trade offer
- **AND** SHALL NOT emit a config-related log line for that bot

#### Scenario: Master account is the bot itself
- **WHEN** the bot's master account ID matches the bot's own Steam ID
- **THEN** the system SHALL NOT send a trade offer to avoid self-trading
- **AND** log a warning that CS items were found but master is self

#### Scenario: No master configured
- **WHEN** a bot has no master account configured
- **THEN** the system SHALL log a warning
- **AND** not attempt to send a trade notification

#### Scenario: Trade offer sending fails
- **WHEN** `Bot.Actions.SendInventory()` fails for any reason
- **THEN** the system SHALL log the error
- **AND** not retry automatically
