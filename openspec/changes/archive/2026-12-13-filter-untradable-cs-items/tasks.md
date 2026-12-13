# Tasks

## 1. Filtro puro de tradeables

- [x] 1.1 Añadir `ExcludeUntradableItems` (u equivalente) en `ASFPlus/CSItemUtilities.cs` que excluya solo items con `Description != null && !Tradable`, y verificar con tests nuevos en `ASFPlus.Tests` (tradeable pasa, no-tradeable explícito se excluye, sin descripción se conserva, lote vacío → vacío)
- [x] 1.2 Verificar con `dotnet test ASFPlus.Tests --filter CSItemUtilities`

## 2. Forwarder con filtro y log

- [x] 2.1 Aplicar el filtro en `CSItemForwarder.ForwardCsItemsToMaster` (loguear cuántos se omiten; si el lote queda vacío, log y sin oferta) y verificar con tests del forwarder (oferta solo con tradeables, sin oferta si todo es no-tradeable)
- [x] 2.2 Verificar con `dotnet test ASFPlus.Tests --filter CSItemForwarder`

## 3. Verificación de no-regresión

- [x] 3.1 Ejecutar suite completa `dotnet test` y verificar cero fallos ni warnings nuevos

## Workflow follow-up

- Publicar como patch (`1.0.0.1` + tag `v1.0.0.1`) tras archivar este change; el auto-update lo distribuye sin cambios de config.
