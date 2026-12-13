# Proposal

## Why

ASF publicó la estable `7.0.0.12` (fix de seguridad GHSA-mc53-vp9p-9c23 en `loot&`) y seguimos pinchados en `7.0.0.11`. Hay que heredar el fix sin saltar a pre-releases `7.0.1.x`.

## What Changes

- Actualiza el submódulo `ArchiSteamFarm` de `7.0.0.11` (`87e5585`) a `7.0.0.12` (`8591054`).
- Bump de versión del plugin de `2.0.0.0` a `2.0.1.0` (patch de compatibilidad, sin funcionalidad nueva).
- No hay cambios funcionales del plugin; solo recompilación contra el nuevo ASF.
- No se apunta a `7.0.1.x` (pre-release, solo usuarios avanzados).

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

Ninguna — no cambian requisitos de comportamiento del plugin. Cambio de tooling/compatibilidad puro (`skip_specs: true`).

## Impact

- Afectado: submódulo `ArchiSteamFarm`, `Directory.Build.props` (`<Version>`), binarios publicados del plugin.
- APIs: sin breaking changes para el plugin (`OnBotCommand`, `IBot*`, `IGitHubPluginUpdates` intactos). El fix del core (`Commands.cs` pasa `steamID` a `ResponseAdvancedLootByAssetRarity`) no toca código del plugin.
- Riesgo conocido (no bloqueante): el plugin hace fan-out multi-bot (`CRAFTBADGE`, `ADDFRIEND`, `SETINVPRIVACY`, `SETGAMEDETAILSPRIVACY`) sin re-chequear `GetProxyAccess()` en bots destino; se deja como decisión abierta fuera de este bump.
