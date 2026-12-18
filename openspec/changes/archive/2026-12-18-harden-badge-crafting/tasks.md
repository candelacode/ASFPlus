# Tasks

## 1. Crafting request behavior and shared core

- [x] 1.1 Update `BadgeCraftingWebRequest.CraftBadge` to pass `ReturnClientErrors | ReturnServerErrors | AllowInvalidBodyOnErrors` with `maxTries: 1`, accept the resolved profile path and a cancellation token, and return a crafted/rejected/transport outcome instead of a bare bool; verify `dotnet test ASFPlus.Tests -c Release -p:ContinuousIntegrationBuild=true --nologo --filter "FullyQualifiedName~BadgeCraftingWebRequestTests"` passes with added outcome/classification cases.
- [x] 1.2 Refactor `BadgeCraftingCommand` into a shared craft core returning crafted/attempted/rejected counts and a summary outcome, remove per-target retry behavior, log one summary per run, pass cancellation through fetch/craft/delay, and reuse the profile path resolved during fetch; verify focused `BadgeCraftingCommandTests` cover counts, rejected target attempted once, continuation to other targets, existing zero-craftable reply, and cancellation.
- [x] 1.3 Pass the `OnBotCommand` cancellation token through `ASFPlus.ResponseCraftBadgeCommand` and `BadgeCraftingCommand.ResponseCraftBadge` without changing command parsing, routing, access checks, or reply strings; verify `ASFPlusTests`/command parsing tests and `dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo` succeed with 0 warnings.

## 2. Authenticated badge-crafting endpoint

- [x] 2.1 Add request validation for bot name (reusing `BotConfigRequestValidator.IsValidBotName`) and optional positive count; verify new request validator tests cover valid request, invalid bot names, zero/negative counts, and null request.
- [x] 2.2 Add `CraftBadgesRequest`/`BadgeCraftResult` models, `BadgeCraftingController` under `Api/BadgeCrafting` with `POST Craft`, exact bot resolution, connected check, 400/404/409/503 mapping, 200 structured counts/no-craftable result, request cancellation propagation, and one summary log; verify controller tests cover each status/result case and `BadgeCraftingControllerSecurityTests` asserts `ArchiController`, no `AllowAnonymous`, and the expected action.
- [x] 2.3 Wire the shared craft core into the controller without duplicating fetch/craft loops; verify existing command tests and endpoint tests pass together with `dotnet test ASFPlus.Tests -c Release -p:ContinuousIntegrationBuild=true --nologo`.

## 3. Plugin documentation and release bookkeeping

- [x] 3.1 Update `architecture.md` and `README.md` with the quieter rejection handling, cancellation behavior, `POST /Api/BadgeCrafting/Craft` request/response/error contract, and automation usage; verify the documented route and fields match the controller code.
- [x] 3.2 Bump `Directory.Build.props` to the next 4-part patch version, add the matching `CHANGELOG.md` section, and update the README/version references; verify version, git tag convention, changelog entry, and README agree.

## 4. Integration verification

- [x] 4.1 Run the full ASFPlus release build and test suite (`dotnet build ASFPlus.slnx -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo` and `dotnet test ASFPlus.Tests -c Release --no-build --nologo`); verify 0 warnings/errors and all tests pass.
- [x] 4.2 Run `openspec validate "harden-badge-crafting" --strict`; verify the change validates with no warnings.

## Workflow follow-up

- Archive the change after implementation and review are complete.
- Verify the archived `badge-crafting` and `badge-crafting-api` specs match the implemented command and endpoint contracts.
