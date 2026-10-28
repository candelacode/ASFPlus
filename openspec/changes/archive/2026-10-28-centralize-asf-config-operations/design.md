# Design

## Context

The plugin already exposes `/Api/BotManager` through ASF IPC. `BotManagementService` resolves ASF's config folder as `Directory.GetCurrentDirectory()/config`, matching ASF's process context. SteamTools currently performs additional template, creation, status, and level-up config operations outside that plugin boundary.

See proposal.md for motivation and `specs/bot-config-management/spec.md` for the endpoint behavior.

## Goals / Non-Goals

**Goals:**
- Make ASFPlus the only component in this integration that directly reads or writes ASF bot config files.
- Expose typed, domain-specific operations for the SteamTools workflows.
- Preserve existing BotManager endpoints and the level-up JSON semantics.

**Non-Goals:**
- General-purpose file access endpoints.
- Moving level-up orchestration, database state, or farmer settings into ASFPlus.
- Changing the existing `/Api/BotManager` routes or response contracts.

## Decisions

- **Add a dedicated config controller and service.** Keep `BotManagerController` focused on enable/disable state and add `BotConfigController` with a `BotConfigService`. This avoids turning the existing controller/service into a catch-all and keeps config behavior directly testable.
- **Resolve files in ASF's process context.** The service uses the same active config directory as the existing bot-management service (`Directory.GetCurrentDirectory()` plus ASF's `config` directory). Centralize the resolution so both plugin services cannot silently target different folders. Validate bot names before constructing paths; no endpoint accepts a path from a caller.
- **Keep the wire contract aligned with SteamTools.** Implement `GET /Api/BotConfig/Templates`, `POST /Api/BotConfig/Create`, `POST /Api/BotConfig/Status`, `POST /Api/BotConfig/LevelUp/Inspect`, and `PUT /Api/BotConfig/LevelUp/Preferences`. Use request bodies for create/status/level-up operations; credentials are not placed in URLs.
- **Templates preserve the existing workflow payload.** Return the bot name and template data currently consumed by SteamTools. The endpoint is protected by ASF IPC authentication; payloads and passwords must not be logged. Redacting the existing UI preview is deliberately outside this change.
- **Inspect and update narrowly for level-up.** Inspection returns existence/JSON-validity and nullable `SendCSItems` metadata, never the complete config JSON. Preference updates use an allow-list of `FarmingPreferences`, `TradingPreferences`, `SendCSItems`, and `LootableTypes`, preserve unrelated keys, and keep the current optional-value and idempotency semantics.
- **Preserve create-config behavior.** Build the same whitelisted properties and defaults as the existing SteamTools builder. Reject invalid names, missing templates, and target `.json` or `.zip` conflicts before writing.
- **Rely on ASF's existing IPC security.** `/Api` requests are authenticated by ASF before reaching plugin controllers. Do not add a second password mechanism or expose unauthenticated routes; cover the endpoint access contract in tests/documentation.
- **Keep existing bot-management routes stable.** The new service can share config-directory resolution and safe name validation, but must not alter the `/Api/BotManager` route shapes or caller-visible behavior.

## Risks / Trade-offs

- [SteamTools and ASFPlus DTOs drift] → Mitigation: define the same request/response fields in both designs, add serialization/client contract tests, and deploy the plugin first.
- [A malformed bot name reaches a file path] → Mitigation: validate names before any path construction and test traversal/rooted-name cases.
- [Template payloads contain credentials] → Mitigation: preserve only the existing authenticated workflow, send credentials in bodies, and never log template or request payloads; address preview redaction separately.
- [Filesystem failure leaves a partially written config] → Mitigation: write the completed JSON through a temporary file in the same directory and replace the target only after the write succeeds, or otherwise guarantee no success response before the write is complete.
- [ASF config folder is missing or unreadable] → Mitigation: preserve graceful empty/not-configured responses for listing and status; return actionable failure results for create and level-up updates.

## Migration Plan

1. Add the config service, controller, request/response models, and service/controller tests.
2. Verify each endpoint uses the active ASF config directory and the existing ASF IPC authentication boundary.
3. Coordinate DTO and error mapping with the SteamTools client change; test both sides against the same JSON fixtures.
4. Deploy ASFPlus before SteamTools. Existing BotManager callers continue working unchanged.
5. Rollback by removing the new plugin release if needed; old SteamTools builds continue to use their prior path-based behavior.

## Open Questions

None blocking. Template preview redaction is a separate decision and is not part of this change.
