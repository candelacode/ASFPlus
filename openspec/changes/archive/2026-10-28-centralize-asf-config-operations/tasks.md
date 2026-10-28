# Tasks

## 1. Config API service and controller

- [x] 1.1 Add typed request/response models for templates, config creation, batch status, level-up inspection, and level-up preference updates; verify model validation tests cover invalid bot names and malformed inputs.
- [x] 1.2 Add a shared active-config-directory resolver and safe bot-name/path validation for the config and BotManager services; verify tests cover the active ASF directory, path traversal, missing directory, and cross-platform case-insensitive status matching.
- [x] 1.3 Implement template listing, config creation, and batch status operations in the config service; verify service tests cover ordering, ASF.json exclusion, allowed created properties/defaults, conflicts, and unreadable-directory behavior.
- [x] 1.4 Add the `/Api/BotConfig` controller routes matching the SteamTools contract; verify controller tests cover request/response shapes, validation/error mapping, and that existing `/Api/BotManager` route tests remain unchanged.

## 2. Level-up config operations

- [x] 2.1 Implement safe level-up inspection returning config validity and nullable `SendCSItems` metadata without returning full config contents; verify tests cover missing, malformed, unreadable, and valid configs.
- [x] 2.2 Implement narrow preference updates that preserve unrelated properties and current optional-value semantics; verify tests cover flip, restore, SendCSItems absence, LootableTypes behavior, idempotency, and failed writes.
- [x] 2.3 Ensure config endpoint requests use ASF's existing IPC authentication boundary and do not log request bodies, template payloads, or credentials; verify route/auth tests and logging assertions.

## 3. Documentation and verification

- [x] 3.1 Document the new authenticated `/Api/BotConfig` operations and request/response contract for SteamTools; verify the documentation matches the SteamTools Refit models.
- [x] 3.2 Run the ASFPlus build and test suite, then `openspec validate --change centralize-asf-config-operations --strict`; verify all tests pass and the change validates.

## Workflow follow-up

- Apply ASFPlus before the coordinated SteamTools change so the additive endpoints are available first.
- After both implementations pass verification, sync the changed specs and archive each change in its own OpenSpec root.
