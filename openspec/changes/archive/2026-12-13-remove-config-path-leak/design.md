# Design

## Context

Ver `proposal.md` para la motivación. Estado actual: `BotConfigService.GetStatuses` enumera el directorio activo (`AsfConfigDirectory.ConfigDirectoryPath`, resuelto desde `Directory.GetCurrentDirectory()` + `SharedInfo.ConfigDirectory`) y devuelve `BotConfigStatusResponse(statuses, configDirectoryPath)`. `BotConfigController` lo expone tal cual bajo la auth IPC de ASF. SteamTools lo cachea en `AsfBotConfigService.AsfConfigDirectoryPath` → `SteamBotDto.AsfConfigDirectoryPath` → tooltip en `BotStatusCell.razor`. Con ASF remoto/contenerizado esa ruta es inútil y fuga layout del servidor.

## Goals / Non-Goals

**Goals:**
- Eliminar `configDirectoryPath` del contrato `POST /Api/BotConfig/Status` sin cambiar la resolución de estados.
- Mantener compatibilidad de rutas, auth y semántica `Configured|Zipped|NotConfigured` (JSON gana si hay ambos).
- Dejar el filesystem encapsulado dentro del proceso ASF (el plugin sigue leyendo disco local).

**Non-Goals:**
- No se cambia `AsfConfigDirectory` ni la resolución del directorio activo (sigue siendo `GetCurrentDirectory()` + `config`).
- No se tocan `/Api/BotManager/*` ni el resto de `/Api/BotConfig/*`.
- No se adaptan los consumidores `steam-tools/` en este change (change separado).

## Decisions

- **Quitar el campo en vez de hacerlo opcional/nulo.** Alternativa: devolver `null` o string vacío para no romper. Se descarta porque perpetúa un campo muerto en el contrato y los clientes seguirían ramificando sobre él. Corte limpio + bump de versión del plugin.
- **Respuesta = solo `statuses`.** Alternativa: sustituir por un identificador opaco de instancia (p.ej. hash del directorio). Se descarta: ningún consumidor lo necesita para decidir; el diagnóstico va a logs del servidor.
- **Logs servidor, no contrato.** La ruta efectiva sigue disponible en logs ASF (`LogGenericInfo`/`LogGenericWarning`) para diagnóstico local, nunca en el JSON IPC.

## Risks / Trade-offs

- [Breaking change] Clientes viejos que lean `result.configDirectoryPath` fallarán en deserialización estricta → Mitigación: coordinar con el change de `steam-tools/` (quitar `AsfConfigDirectoryPath` del DTO y el tooltip) y publicar ambos a la vez; `System.Text.Json` por defecto ignora propiedades extra en el otro sentido, pero aquí la propiedad desaparece, así que el cliente debe actualizarse.
- [Tests con rutas duras] `BotConfigServiceTests` / `BotConfigControllerTests` asertan el path → Mitigación: actualizarlos en el mismo change a asertar ausencia del campo y estados por bot.
- [Resolución `GetCurrentDirectory()`] Sigue frágil si ASF cambia su working dir (servicio vs docker) → Mitigación: fuera de alcance; se documenta como Open Question para un spike posterior (resolver vía base del dominio ASF en vez de CWD).

## Migration Plan

1. Implementar en ASFPlus (tasks.md), actualizar tests, `dotnet test`.
2. Publicar release del plugin (bump 4-part en `Directory.Build.props` + tag `vX.Y.Z.W`).
3. En `steam-tools/` (change aparte): quitar `AsfConfigDirectoryPath` de `BotConfigStatusResponse` cliente, `AsfBotConfigService`, `SteamBotDto`, `SteamBotListProjector` y tooltip; sustituir tooltip por `Active config` / `Zipped config` / `No config available` sin ruta.
4. Rollback: revertir release del plugin; el contrato viejo vuelve a incluir el path.

## Open Questions

- Ninguna que bloquee specs o tareas. Spike futuro: ¿puede `AsfConfigDirectory` resolverse sin `GetCurrentDirectory()` (p.ej. `AppContext.BaseDirectory`) para robustez en servicio/docker? No cambia este contrato.
