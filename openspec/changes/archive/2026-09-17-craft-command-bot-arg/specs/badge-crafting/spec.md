## MODIFIED Requirements

### Requirement: Craft all craftable badges command

The plugin SHALL respond to the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command sent to a bot, causing it to craft every Steam badge it is able to craft. The command SHALL accept a leading bot-name argument (`CRAFTBADGES <botName> [count]`) following the same convention as `ADDFRIEND`, `redeem`, and the privacy commands; the target bot is resolved from that name. When `args[1]` parses as a positive integer, the command SHALL treat it as the badge count for the bot that received the command (bare-count form, e.g. typed manually in the bot's own chat).

#### Scenario: Bot-name-first form crafts for the named bot

- **WHEN** a user with Master access sends `CRAFTBADGES <botName>` (command received by any connected bot)
- **AND** the named bot exists, is connected, and has craftable badges
- **THEN** the plugin crafts every craftable badge of the named bot
- **AND** responds `<namedBot> Crafted <success>/<total> badge(s) successfully.`

#### Scenario: Unknown bot name in craft command

- **WHEN** a user with Master access sends `CRAFTBADGES <unknownBot>`
- **THEN** the plugin responds `<bot> Bot not found.` (using the receiving bot's name prefix)
- **AND** crafts no badges

#### Scenario: Bot is connected and has craftable badges

- **WHEN** a user with Master access sends `CRAFTBADGE` (or `CB`) to a connected bot
- **AND** the bot has at least one craftable badge
- **THEN** the plugin fetches the bot's craftable badges from its Steam Community badges page
- **AND** crafts each craftable badge (normal and foil variants as available)
- **AND** reports how many badges were crafted successfully

#### Scenario: Bot has no craftable badges

- **WHEN** a user with Master access sends `CRAFTBADGE` to a connected bot
- **AND** the bot has no craftable badges
- **THEN** the plugin responds `<bot> Error: No craftable badges found.`

#### Scenario: Bot is not connected

- **WHEN** the `CRAFTBADGE` command is sent to a bot that is not connected and logged on
- **THEN** the plugin responds `<bot> Error: Bot is not connected.`
- **AND** does not attempt to fetch or craft any badges

#### Scenario: Network error during badge fetch

- **WHEN** the plugin cannot fetch the bot's craftable badges page (network failure)
- **THEN** the plugin responds `<bot> Error: Failed to fetch craftable badges (network error).`
- **AND** does not attempt to craft any badges

#### Scenario: Insufficient access

- **WHEN** a user without Master access sends `CRAFTBADGE`
- **THEN** the plugin does not execute the craft
- **AND** ASF rejects the command as unauthorized

### Requirement: Optional craft count parameter

The `CRAFTBADGE`/`CRAFTBADGES`/`CB` command SHALL accept an optional positive integer count argument. In bot-name-first form the count is `args[2]` (`CRAFTBADGES <botName> <count>`); in bare form it is `args[1]` (`CRAFTBADGE <count>`). A non-numeric `args[1]` SHALL always be treated as a bot name (never as an invalid count). When a count is provided, the plugin SHALL craft at most that many craftable badges; when no count is provided, the plugin SHALL craft every craftable badge (existing behavior).

#### Scenario: Bot-name-first form with count

- **WHEN** a user with Master access sends `CRAFTBADGES <botName> 2`
- **AND** the named bot has at least 2 craftable badges
- **THEN** the plugin crafts at most 2 badges of the named bot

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

- **WHEN** a user with Master access sends `CRAFTBADGE 0` or `CRAFTBADGE -1` to a connected bot
- **THEN** the plugin responds `<bot> Error: Invalid badge count.`
- **AND** crafts no badges

#### Scenario: Non-numeric first argument is a bot name, not an invalid count

- **WHEN** a user with Master access sends `CRAFTBADGE abc` and no bot named `abc` exists
- **THEN** the plugin responds `<bot> Bot not found.`
- **AND** crafts no badges

#### Scenario: Invalid count in bot-name-first form

- **WHEN** a user with Master access sends `CRAFTBADGES <botName> 0` or `CRAFTBADGES <botName> -1`
- **THEN** the plugin responds `<bot> Error: Invalid badge count.`
- **AND** crafts no badges

#### Scenario: Count with no craftable badges

- **WHEN** a user with Master access sends a `CRAFTBADGE` command with a count to a connected bot
- **AND** the bot has no craftable badges
- **THEN** the plugin responds `<bot> Error: No craftable badges found.`
