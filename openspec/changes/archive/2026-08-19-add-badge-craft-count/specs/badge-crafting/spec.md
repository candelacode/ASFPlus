## ADDED Requirements

### Requirement: Optional craft count parameter
The `CRAFTBADGE`/`CRAFTBADGES`/`CB` command SHALL accept an optional positive integer count argument. When a count is provided, the plugin SHALL craft at most that many craftable badges; when no count is provided, the plugin SHALL craft every craftable badge (existing behavior).

#### Scenario: No count crafts all badges
- **WHEN** a user with Master access sends `CRAFTBADGE` to a connected bot without an additional count argument
- **AND** the bot has craftable badges
- **THEN** the plugin crafts every craftable badge

#### Scenario: Count limits the number of badges crafted
- **WHEN** a user with Master access sends `CRAFTBADGE 2` to a connected bot
- **AND** the bot has at least 2 craftable badges
- **THEN** the plugin crafts at most 2 badges

#### Scenario: Count exceeds available badges
- **WHEN** a user with Master access sends `CRAFTBADGE 10` to a connected bot
- **AND** the bot has fewer than 10 craftable badges
- **THEN** the plugin crafts all available craftable badges and reports the actual number crafted

#### Scenario: Invalid count
- **WHEN** a user with Master access sends `CRAFTBADGE 0`, `CRAFTBADGE -1`, or `CRAFTBADGE abc` to a connected bot
- **THEN** the plugin responds with an error or usage message
- **AND** crafts no badges

#### Scenario: Count with no craftable badges
- **WHEN** a user with Master access sends a `CRAFTBADGE` command with a count to a connected bot
- **AND** the bot has no craftable badges
- **THEN** the plugin responds indicating no craftable badges were found