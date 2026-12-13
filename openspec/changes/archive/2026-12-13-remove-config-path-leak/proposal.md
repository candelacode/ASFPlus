# Proposal

## Why

La vista `/bots` de SteamTools muestra en el tooltip `Active config in C:\...\config` porque `POST /Api/BotConfig/Status` devuelve la ruta absoluta del servidor ASF (`configDirectoryPath`) y el WebApp la propaga hasta el browser. Al migrar a dos servicios independientes (ASF remoto/contenerizado + SteamTools separado), esa ruta deja de tener sentido para el cliente, fuga layout del servidor y acopla la UI al filesystem de ASF. Todo debe resolverse por endpoints, sin depender de rutas fijas.

## What Changes

- **BREAKING**: `POST /Api/BotConfig/Status` deja de incluir `configDirectoryPath` en `BotConfigStatusResponse`. La respuesta contiene solo `statuses` (`Configured|Zipped|NotConfigured` por bot).
- `BotManagementService` / `BotConfigService` siguen leyendo el disco local (es su trabajo dentro del proceso ASF), pero ya no exponen la ruta al exterior.
- Se elimina la propagación de la ruta en la cadena ASFPlus → SteamTools (`AsfConfigDirectoryPath`, `SteamBotDto.AsfConfigDirectoryPath`, tooltip de `BotStatusCell.razor`) — ese consumo se actualiza en un change separado en `steam-tools/`, aquí solo se define el contrato.
- Los diagnósticos de ruta quedan del lado servidor (logs ASF), nunca en el contrato IPC.

## Capabilities

### New Capabilities

- Ninguna.

### Modified Capabilities

- `bot-config-management`: el requisito "Config status is resolved in the active ASF directory" deja de exigir que la respuesta incluya el directorio efectivo; el estado por bot se resuelve igual contra el directorio activo, pero el path no se expone.

## Impact

- Afecta a `ASFPlus/BotConfigApiModels.cs` (`BotConfigStatusResponse`), `ASFPlus/BotConfigService.cs:GetStatuses`, `ASFPlus/BotConfigController.cs` y sus tests (`BotConfigServiceTests`, `BotConfigControllerTests`, `BotControllerTests`).
- Consumidores: `SteamTools.ASF.Client` (`BotConfigStatusResponse`), `SteamTools.Application` (`AsfBotConfigService`, `SteamBotListProjector`), `SteamTools.Shared` (`SteamBotDto`), `SteamTools.WebApp` (`BotStatusCell.razor`). Se adaptan en un change posterior en `steam-tools/`; este change solo rompe el contrato de forma intencionada y documentada.
- Sin cambios en `/Api/BotManager` ni en auth IPC.
