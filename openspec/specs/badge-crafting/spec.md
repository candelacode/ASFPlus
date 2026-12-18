# Badge Crafting Specification

## Purpose

Defines the badge-crafting command that lets a bot craft its craftable Steam badges, granting 100 XP per badge and enabling Steam profile level-ups.

## Requirements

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

### Requirement: Craft command bot-name-first routing
The command SHALL accept a leading bot-name argument (`CRAFTBADGES <botName>`) following the same convention as `ADDFRIEND`, `redeem`, and the privacy commands; the target bot is resolved from that name.

#### Scenario: Bot-name-first form crafts for the named bot
- **WHEN** a user with Master access sends `CRAFTBADGES <botName>` (command received by any connected bot)
- **AND** the named bot exists, is connected, and has craftable badges
- **THEN** the plugin crafts every craftable badge of the named bot
- **AND** responds `<namedBot> Crafted <success>/<total> badge(s) successfully.`

#### Scenario: Unknown bot name in craft command
- **WHEN** a user with Master access sends `CRAFTBADGES <unknownBot>`
- **THEN** the plugin responds `<bot> Bot not found.` (using the receiving bot's name prefix)
- **AND** crafts no badges

### Requirement: Craft badge grants XP and can level up
Crafting each badge SHALL grant 100 XP to the bot's Steam profile, which may cause the profile to level up as a result of the crafted badge(s).

#### Scenario: Single badge crafted grants XP
- **WHEN** the plugin successfully crafts one badge
- **THEN** the bot's Steam profile gains 100 XP from that badge

#### Scenario: Crafting enough badges levels up the profile
- **WHEN** the plugin crafts enough badges that the accumulated XP crosses the next profile level threshold
- **THEN** the bot's Steam profile levels up

### Requirement: Craft failure does not halt remaining badges
A rejected or failed craft attempt for one badge SHALL NOT prevent the plugin from attempting the remaining craftable badges or remaining sets of the same game. A rejected response SHALL be treated as target exhaustion for the invocation and SHALL NOT be retried automatically; the attempt SHALL be counted once in the attempted total.

#### Scenario: One craft fails among many
- **WHEN** crafting multiple badges and one craft request fails
- **THEN** the plugin continues crafting the other badges
- **AND** the final response reports only the confirmed successfully crafted count

#### Scenario: Rejected target is not retried
- **WHEN** Steam rejects a craft attempt for a target
- **THEN** the plugin counts one rejected attempt, stops attempting that target for this invocation, and continues with the remaining targets without repeating the rejected request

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

### Requirement: Craft count argument form
The command SHALL accept an optional positive integer count argument: in bot-name-first form the count is `args[2]` (`CRAFTBADGES <botName> <count>`); in bare form it is `args[1]` (`CRAFTBADGE <count>`). A non-numeric `args[1]` SHALL always be treated as a bot name (never as an invalid count).

#### Scenario: Bot-name-first form with count
- **WHEN** a user with Master access sends `CRAFTBADGES <botName> 2`
- **AND** the named bot has at least 2 craftable badges
- **THEN** the plugin crafts at most 2 badges of the named bot

#### Scenario: Non-numeric first argument is a bot name, not an invalid count
- **WHEN** a user with Master access sends `CRAFTBADGE abc` and no bot named `abc` exists
- **THEN** the plugin responds `<bot> Bot not found.`
- **AND** crafts no badges

#### Scenario: Invalid count in bot-name-first form
- **WHEN** a user with Master access sends `CRAFTBADGES <botName> 0` or `CRAFTBADGES <botName> -1`
- **THEN** the plugin responds `<bot> Error: Invalid badge count.`
- **AND** crafts no badges

### Requirement: Machine-readable reply contract for automation

Every reply SHALL be prefixed with the target bot name in angle brackets (`<bot> ...`) so callers can detect bot-name mismatches. Success SHALL be detectable by the `Crafted <success>/<total>` marker; failure SHALL be detectable by the `Error:` prefix (matched case-insensitively). The contract SHALL remain human-readable for manual ASF command use.

#### Scenario: Caller detects success

- **WHEN** steam-tools receives a reply containing `Crafted <success>/<total>`
- **THEN** it treats the craft step as successful and records the counts

#### Scenario: Caller detects failure

- **WHEN** steam-tools receives a reply containing `Error:`
- **THEN** it fails the craft step with the text after `Error:` as the reason

### Requirement: Crafting honors caller cancellation

A badge-crafting operation SHALL stop issuing new craft attempts and stop waiting between attempts when the caller cancels it. Cancellation SHALL NOT be reported as a completed craft run.

#### Scenario: Cancellation stops the crafting loop

- **WHEN** the caller cancels while a badge-crafting operation is still running
- **THEN** no new craft attempts are sent after cancellation
- **AND** the operation does not report a successful summary

### Requirement: Craft run logs one summary outcome

A badge-crafting run SHALL log one summary outcome containing the confirmed crafted, attempted, and rejected counts. Expected craft rejections SHALL NOT be logged as repeated per-retry request-failure warnings.

#### Scenario: Run with exhausted targets logs one summary

- **WHEN** a badge-crafting run confirms 30 crafts and rejects 2 exhausted targets
- **THEN** the run logs one summary with crafted 30, attempted 32, and rejected 2
- **AND** the rejected probes do not produce repeated request-failure warnings

#### Scenario: Manual command reply stays machine-readable

- **WHEN** the same run is triggered by the `CRAFTBADGES` command
- **THEN** the command reply remains `<bot> Crafted <success>/<total> badge(s) successfully.`
