# Proposal

## Why

SteamTools currently reads and writes ASF bot config files through a separately configured filesystem path, which can diverge from the configuration directory used by the running ASF instance. ASFPlus runs inside ASF and already owns bot-management IPC endpoints, making it the natural boundary for all ASF config-directory operations.

## What Changes

- Add a configuration-focused ASF IPC controller and service for listing config templates, creating bot configs, resolving config status for requested bots, and the config inspection/preferences updates used by level-up.
- Perform config file discovery, validation, JSON transformation, and writes inside ASFPlus against the active ASF config directory.
- Keep endpoints domain-specific; do not expose arbitrary filesystem paths or general file read/write operations.
- Preserve the existing `/Api/BotManager` routes and behavior for callers that manage bot enable/disable state.
- Keep level-up workflow orchestration and state persistence in SteamTools; ASFPlus owns only the ASF config-file operations requested by that workflow.

## Capabilities

### New Capabilities

- `bot-config-management`: ASF IPC operations for bot config templates, creation, status, and safe config inspection/preferences updates.

### Modified Capabilities

None.

## Impact

- `ASFPlus` plugin config service and a dedicated controller alongside `BotManagerController`.
- ASFPlus controller/service tests and OpenSpec API behavior coverage.
- Matching typed request/response contracts in `steam-tools/SteamTools.ASF.Client` and `SteamTools.Shared`.
- Existing BotManager endpoints remain compatible; the new endpoints are consumed by the coordinated SteamTools change.

Template responses and level-up inspection must avoid creating new paths for raw config contents or credentials to be exposed beyond the existing SteamTools workflow. The exact safe response shapes belong in the design.
