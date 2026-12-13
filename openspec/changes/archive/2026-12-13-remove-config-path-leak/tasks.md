# Tasks

## 1. Contrato Status sin ruta

- [x] 1.1 Quitar `ConfigDirectoryPath` de `BotConfigStatusResponse` en `ASFPlus/BotConfigApiModels.cs` y verificar que el proyecto compila (`dotnet build`)
- [x] 1.2 Actualizar `BotConfigService.GetStatuses` para devolver solo `statuses` (JSON gana, `NotConfigured` si falta/ilegible) y verificar con `BotConfigServiceTests` existentes ajustados
- [x] 1.3 Revisar `BotConfigController.GetStatuses` (sin cambios de ruta ni auth) y verificar que el envelope `GenericResponse<BotConfigStatusResponse>` serializa sin el campo eliminado

## 2. Tests y docs del plugin

- [x] 2.1 Actualizar `BotConfigServiceTests` (quitar asserts de path, añadir caso "respuesta sin ruta") y verificar con `dotnet test ASFPlus.Tests --filter BotConfigServiceTests`
- [x] 2.2 Actualizar `BotConfigControllerTests` / `BotControllerTests` que aserten `configDirectoryPath` y verificar con `dotnet test ASFPlus.Tests --filter BotConfigController`
- [x] 2.3 Actualizar `README.md` y `architecture.md` (tabla `POST /Api/BotConfig/Status` y sección Bot config API ya no documentan `configDirectoryPath`) y verificar con `openspec validate remove-config-path-leak`

## 3. Verificación de no-regresión

- [x] 3.1 Ejecutar suite completa `dotnet test` del plugin y verificar cero fallos ni warnings nuevos
- [x] 3.2 Verificar manualmente que `POST /Api/BotConfig/Status` responde solo `statuses` y que ningún otro endpoint `/Api/BotManager/*` cambió de forma o comportamiento

## Workflow follow-up

- Crear el change espejo en `steam-tools/` para quitar `AsfConfigDirectoryPath` de `BotConfigStatusResponse` cliente, `AsfBotConfigService`, `SteamBotDto` y el tooltip de `BotStatusCell.razor`.
- Publicar release del plugin (bump 4-part en `Directory.Build.props` + tag) tras archivar este change.
