# Design

## Context

Ver `proposal.md` para la motivación. Estado actual: `CSItemForwarder.ForwardCsItemsToMaster` envía a `SendInventory` el lote íntegro detectado por `GetInventory`. La oferta es todo-o-nada: un solo item no-tradeable provoca `(26)` y tumba el forwarding de los tradeables. `ArchiSteamFarm.Steam.Data.Asset` ya expone `Tradable` (`Description?.Tradable ?? false`), así que no hace falta ninguna fuente de datos nueva.

## Goals / Non-Goals

**Goals:**
- Que un item no-tradeable nunca llegue a la trade offer.
- Que el motivo sea visible en el log (conteo de omitidos).

**Non-Goals:**
- No cambia la validación del master, el opt-in `SendCSItems`, ni la política de no-reintento.
- No se parte la oferta en envíos por item (se conserva una sola oferta por lote).

## Decisions

- **Filtro como función pura en `CSItemUtilities`** (p. ej. `ExcludeUntradableItems`). Alternativa: filtrar inline en el forwarder. Se descarta porque el proyecto concentra la lógica pura/testeable en `CSItemUtilities`/`CSBotConfig`, y el filtro merece tests unitarios sin mocks de `Bot`.
- **Fail-open ante descripción ausente: solo se excluye con `Description != null && !Tradable`.** Alternativa: usar `Asset.Tradable` tal cual (que es `false` sin descripción). Se descarta: un snapshot incompleto condenaría esos items a no viajar nunca; con fail-open se conservan y el siguiente scan los reintenta. El riesgo inverso (un no-tradeable sin descripción que tumbe la oferta) sigue cubierto por el log de fallo existente.
- **El forwarder loguea los omitidos y no envía oferta si el lote queda vacío.** Sin oferta vacía: `SendInventory` con lista vacía no tiene sentido y `ForwardCsItemsToMaster` ya retorna pronto con lote vacío.

## Risks / Trade-offs

- [Snapshot de Steam marca tradeable algo que no lo es (o viceversa)] → el skip es temporal: el item sigue en el inventario y el próximo scan lo reintenta. Mitigación: log con conteo para hacerlo visible.
- [`InventoryDescription.Tradable` depende del parsing de ASF] → sin dependencia nueva; si ASF cambia la semántica, el filtro hereda su criterio, que es el mismo que usa el resto del ecosistema.

## Migration Plan

1. Implementar en este repo (tasks.md), `dotnet test`.
2. Publicar como patch (`1.0.0.1` + tag) tras archivar; los usuarios lo reciben por auto-update sin cambiar config.

## Open Questions

Ninguna.
