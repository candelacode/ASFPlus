# Spec Delta

## MODIFIED Requirements

### Requirement: Craft failure does not halt remaining badges
A rejected or failed craft attempt for one badge SHALL NOT prevent the plugin from attempting the remaining craftable badges or remaining sets of the same game. A rejected response SHALL be treated as target exhaustion for the invocation and SHALL NOT be retried automatically; the attempt SHALL be counted once in the attempted total.

#### Scenario: One craft fails among many
- **WHEN** crafting multiple badges and one craft request fails
- **THEN** the plugin continues crafting the other badges
- **AND** the final response reports only the confirmed successfully crafted count

#### Scenario: Rejected target is not retried
- **WHEN** Steam rejects a craft attempt for a target
- **THEN** the plugin counts one rejected attempt, stops attempting that target for this invocation, and continues with the remaining targets without repeating the rejected request

## ADDED Requirements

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
