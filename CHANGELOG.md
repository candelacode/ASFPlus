# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/).

## [1.1.0.0] - 2027-01-01

### Added
- Authenticated farming-status API `POST /Api/BotManager/FarmingStatus` (`{ botNames: [...] }`) returning one structured entry per requested bot: farming state (`Farming`/`Idle`/`Paused`/`NotConnected`/`NotLoaded`), queue and remaining-work counts, currently farming games, and plugin-observed transition timestamps (loaded, logged on, disconnected, farming started/stopped/finished with the last finish's farmed-something flag), so clients no longer parse localized `status` command text or infer nothing-to-farm from polling. The endpoint is read-only; unknown or archived bots report `NotLoaded` inside the batch instead of failing it, and missing/empty/invalid requests return `400`.
- Per-bot farming/lifecycle transition tracking in the plugin entry point via `IBotCardsFarmerInfo` (started/stopped/finished) alongside the existing init/logon/disconnect handlers.

### Changed
- ArchiSteamFarm submodule bumped from 7.0.0.12 to 7.0.1.10.

## [1.0.0.4] - 2026-12-18

### Added
- Authenticated badge-crafting API `POST /Api/BadgeCrafting/Craft` (`{ botName, count? }`) returning `GenericResponse<BadgeCraftingResult>` with `crafted`, `attempted`, `rejected`, and `message`, with validation (`400`), unknown/unloaded bot (`404`), disconnected bot (`409`), and badges-fetch failure (`503`) mapping and exact bot-name resolution.

### Fixed
- `CRAFTBADGE`/`CRAFTBADGES`/`CB` now treats a rejected Steam craft response as a single exhausted-target attempt per run without repeating the rejected request five times or emitting repeated retry warnings; each run logs one summary with crafted/attempted/rejected counts, reuses the resolved profile link, and honors cancellation end to end.

## [1.0.0.3] - 2026-12-18

### Added
- `FRIENDSTATUS` command: read-only Master-only friend relationship query returning `<botName> <Relationship>` (`Friend`, `RequestInitiator`, `RequestRecipient`, `None`, `Blocked`, `Ignored`, `Suggested`, or `Unknown`) for a bot and numeric SteamID.

### Fixed
- `ADDFRIEND` now reports unknown/unloaded target bots under the requested bot name with an explicit not-loaded/disabled hint (`<requestedBot> Error: Bot not found (not loaded in ASF; it may be disabled).`) instead of the receiving bot's name, and reports disconnected targets with the `Error:` marker (`<bot> Error: Bot is not connected.`).

## [1.0.0.2] - 2026-12-17

### Fixed
- `CRAFTBADGE`/`CRAFTBADGES`/`CB` now reads Steam's `success` result so reported crafted counts match confirmed crafts, repeats crafts for the same game up to its remaining badge levels (normal up to level 5, foil once), and treats normal and foil badges of the same game as distinct targets.

## [1.0.0.1] - 2026-12-13

### Fixed
- Items explicitly reported as non-tradable are excluded from forwarding trade offers and logged. When no tradable item remains, no offer is sent. This avoids Steam error `(26)`, which used to fail the entire offer when a single item was not tradable.

## [1.0.0.0] - 2026-12-13

### Added
- Initial release.
- Bot management REST API (`/Api/BotManager`): enable, disable, enabled-state check, and bot status listing.
- Bot config API (`/Api/BotConfig`): templates, creation from template, status (`Configured`/`Zipped`/`NotConfigured`, no server paths exposed), level-up config inspection, and level-up preference updates.
- CS item forwarding to the master account: logon-time inventory scan and post-trade-offer forwarding, opt-in via `SendCSItems`.
- `CRAFTBADGE` command (aliases `CRAFTBADGES`, `CB`): crafts craftable badges.
- `SETINVPRIVACY`/`INVPRIVACY` and `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY` commands: inventory and game-details privacy.
- `ADDFRIEND` command: invites a numeric SteamID as a friend from a bot.
- Automatic updates via GitHub releases (`ASFPlus-V7.zip`/`ASFPlus-V6.zip` assets).

[1.1.0.0]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.4...v1.1.0.0
[1.0.0.4]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.3...v1.0.0.4
[1.0.0.3]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.2...v1.0.0.3
[1.0.0.2]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.1...v1.0.0.2
[1.0.0.1]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.0...v1.0.0.1
[1.0.0.0]: https://github.com/candelacode/ASFPlus/releases/tag/v1.0.0.0
