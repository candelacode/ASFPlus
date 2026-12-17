# Spec Delta

## MODIFIED Requirements

### Requirement: Craft all craftable badges command
The plugin SHALL respond to the `CRAFTBADGE`/`CRAFTBADGES`/`CB` command sent to a bot, causing it to craft every Steam badge it is able to craft.

#### Scenario: Bot is connected and has craftable badges
- **WHEN** a user with Master access sends `CRAFTBADGE` (or `CB`) to a connected bot
- **AND** the bot has at least one craftable badge
- **THEN** the plugin fetches the bot's craftable badges from its Steam Community badges page
- **AND** crafts each craftable badge (normal and foil variants as available)
- **AND** reports how many badges were confirmed crafted successfully

#### Scenario: Multiple sets of one game are crafted
- **WHEN** the badges page lists a craftable normal badge for a game that has several complete card sets
- **THEN** the plugin repeats the craft for that game until no more sets are craftable or the badge reaches level 5
- **AND** reports every confirmed craft in the success count

#### Scenario: Foil and normal badges for the same game are distinct targets
- **WHEN** the same game has both a craftable normal badge and a craftable foil badge
- **THEN** the plugin treats both as separate craft targets and crafts each as available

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

### Requirement: Craft failure does not halt remaining badges
A failed craft attempt for one badge SHALL NOT prevent the plugin from attempting the remaining craftable badges or remaining sets of the same game.

#### Scenario: One craft fails among many
- **WHEN** crafting multiple badges and one craft request fails
- **THEN** the plugin continues crafting the other badges
- **AND** the final response reports only the confirmed successfully crafted count

### Requirement: Report craft results
The plugin SHALL report the outcome of the badge-crafting command using the machine-readable reply contract: success replies look like `<bot> Crafted <success>/<total> badge(s) successfully.`, and every failure reply looks like `<bot> Error: <reason>`. The success count SHALL include only crafts whose Steam response confirms success.

#### Scenario: Partial success reported
- **WHEN** some but not all craftable badges were crafted successfully
- **THEN** the plugin reports `Crafted <success>/<total>` with the confirmed successful count out of the total attempted

#### Scenario: Steam rejects a craft
- **WHEN** Steam responds that the craft did not succeed
- **THEN** the plugin does not count that craft in the success count

### Requirement: Craft count limit
When a count is provided, the plugin SHALL craft at most that many craftable badges; when no count is provided, the plugin SHALL craft every craftable badge. A zero or negative count SHALL be rejected with an `Invalid badge count` error and SHALL craft no badges.

#### Scenario: No count crafts all badges
- **WHEN** a user with Master access sends `CRAFTBADGE` to a connected bot without an additional count argument
- **AND** the bot has craftable badges
- **THEN** the plugin crafts every craftable badge

#### Scenario: Count limits the number of badges crafted
- **WHEN** a user with Master access sends `CRAFTBADGE 2` to a connected bot
- **AND** the bot has at least 2 craftable badges
- **THEN** the plugin crafts at most 2 badges

#### Scenario: Count spans repeated levels of the same game
- **WHEN** a count of 3 is requested and only one game is craftable with three sets available
- **THEN** the plugin crafts three badges of that game and reports 3 successes

#### Scenario: Count exceeds available badges
- **WHEN** a user with Master access sends `CRAFTBADGE 10` to a connected bot
- **AND** the bot has fewer than 10 craftable badges
- **THEN** the plugin crafts all available craftable badges and reports the actual number crafted

#### Scenario: Invalid count
- **WHEN** a user with Master access sends `CRAFTBADGE 0` or `CRAFTBADGE -1` to a connected bot
- **THEN** the plugin responds `<bot> Error: Invalid badge count.`
- **AND** crafts no badges

#### Scenario: Count with no craftable badges
- **WHEN** a user with Master access sends a `CRAFTBADGE` command with a count to a connected bot
- **AND** the bot has no craftable badges
- **THEN** the plugin responds `<bot> Error: No craftable badges found.`
