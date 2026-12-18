# badge-crafting-api Specification

## Purpose

Provides authenticated ASF IPC operations to craft one bot's Steam badges and return structured craft outcomes for automation callers.

## Requirements

### Requirement: Badge-crafting endpoint validates request inputs

The plugin SHALL expose `POST /Api/BadgeCrafting/Craft` accepting a JSON body with an exact bot name and an optional positive integer count. A missing or invalid bot name or a non-positive count SHALL be rejected with `400 Bad Request` without fetching or crafting any badges.

#### Scenario: Valid request is accepted

- **WHEN** a caller posts a valid bot name and an optional positive count to `POST /Api/BadgeCrafting/Craft`
- **THEN** the endpoint starts badge crafting for that bot with the requested count limit

#### Scenario: Invalid bot name is rejected

- **WHEN** the bot name is missing, blank, `ASF`, or contains path-like or invalid bot-name characters
- **THEN** the endpoint responds `400 Bad Request`
- **AND** no badges are fetched or crafted

#### Scenario: Invalid count is rejected

- **WHEN** the count is zero or negative
- **THEN** the endpoint responds `400 Bad Request`
- **AND** no badges are fetched or crafted

### Requirement: Badge-crafting endpoint resolves the exact bot

The endpoint SHALL resolve only the exact configured bot name without wildcard or pattern expansion. An unknown or unloaded bot SHALL return `404 Not Found`, and a bot that is not connected and logged on SHALL return `409 Conflict`; neither case SHALL fetch or craft badges.

#### Scenario: Unknown bot is not found

- **WHEN** the requested bot name does not match a loaded bot exactly
- **THEN** the endpoint responds `404 Not Found`

#### Scenario: Disconnected bot is rejected

- **WHEN** the requested bot exists but is not connected and logged on
- **THEN** the endpoint responds `409 Conflict`
- **AND** no craft attempts are sent

#### Scenario: Badges fetch failure is reported

- **WHEN** the bot cannot fetch its craftable badges page because of a Steam or network failure
- **THEN** the endpoint responds `503 Service Unavailable`

### Requirement: Badge-crafting endpoint returns structured outcomes

A completed craft operation SHALL return `200 OK` with the confirmed crafted count, attempted count, rejected count, and a human-readable message. Partial success and zero craftable badges SHALL be successful responses with their accurate counts rather than error statuses.

#### Scenario: Partial success returns counts

- **WHEN** 30 crafts are confirmed and 2 craft attempts are rejected
- **THEN** the response reports crafted `30`, attempted `32`, and rejected `2`

#### Scenario: No craftable badges returns zero counts

- **WHEN** the bot has no craftable badges
- **THEN** the response reports crafted `0` and attempted `0`
- **AND** the response is successful

#### Scenario: All crafts confirmed

- **WHEN** every attempted craft is confirmed by Steam
- **THEN** the response reports equal crafted and attempted counts and rejected `0`

### Requirement: Badge-crafting endpoint honors cancellation

When the HTTP request is cancelled, the endpoint SHALL stop issuing new craft attempts and stop waiting between attempts without reporting a successful completion.

#### Scenario: Cancellation stops remaining attempts

- **WHEN** the caller cancels the request after some attempts have started
- **THEN** the endpoint stops issuing new craft attempts
- **AND** the cancelled operation does not report success

### Requirement: Badge-crafting endpoint requires IPC authentication

The badge-crafting endpoint SHALL use ASF's existing IPC authentication and SHALL reject unauthenticated requests.

#### Scenario: Unauthenticated craft request

- **WHEN** a request to the badge-crafting endpoint omits or supplies an invalid ASF IPC credential
- **THEN** ASF rejects the request before the bot is resolved or any badge is crafted

### Requirement: Badge-crafting API does not alter existing endpoints

Adding the badge-crafting endpoint SHALL NOT change the routes, request or response shapes, or behavior of `/Api/BotManager` or `/Api/BotConfig` endpoints.

#### Scenario: Existing endpoints remain compatible

- **WHEN** a caller uses an existing bot-management or bot-config endpoint
- **THEN** its route, response shape, and behavior remain unchanged
