# Proposal

## Why

Un bot con un item no-tradeable en el inventario rompe el forwarding completo: Steam rechaza la oferta entera con `There was an error sending your trade offer. Please try again later. (26)` (al menos un item no está disponible para trade), y como la oferta es todo-o-nada, ni siquiera los items tradeables llegan al master. Caso real: `soymongolo69` con 1 item no-tradeable entre 7 detectados.

## What Changes

- `ForwardCsItemsToMaster` filtra los items antes de llamar a `SendInventory`: solo viajan los tradeables.
- Un item se excluye solo cuando Steam lo declara explícitamente no-tradeable (`Description != null && !Tradable`). Sin descripción se conserva (evita perder items por snapshots incompletos).
- Se loguea cuántos items se omiten por no-tradeables, para que el motivo sea visible en el log en vez de un `(26)` opaco.
- Sin cambios en la resolución del master, en `SendCSItems` opt-in, ni en reintentos (sigue sin reintentar).

## Capabilities

### New Capabilities

- Ninguna.

### Modified Capabilities

- `trade-notification`: el requisito "Send trade notification to master account" pasa de incluir "all detected CS items" a incluir solo los tradeables; los explícitamente no-tradeables se excluyen y se loguean.

## Impact

- `ASFPlus/CSItemUtilities.cs` (filtro puro nuevo, testeable), `ASFPlus/CSItemForwarder.cs` (aplica el filtro + log), `ASFPlus.Tests` (tests del filtro y del forwarder).
- Sin cambios en `/Api/*`, comandos, ni specs de `bot-startup-cs-scan` (el scan sigue detectando igual; el filtro vive en el forwarding común a ambas vías).
