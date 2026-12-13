# Design

## Context

Ver `proposal.md - Why`. Estado actual: submódulo en `7.0.0.11`, plugin en `2.0.0.0`. El delta `7.0.0.11..7.0.0.12` son 2 commits (fix GHSA-mc53-vp9p-9c23 + bump). Sin cambios de `TargetFramework` (`net11.0`) ni de firmas consumidas por el plugin.

## Goals / Non-Goals

**Goals:**
- Pinchar ASF estable `7.0.0.12` y bumpear plugin a `2.0.1.0`.
- Verificar compilación y tests sin regresiones.

**Non-Goals:**
- No saltar a `7.0.1.x` pre-release.
- No cambiar funcionalidad del plugin ni corregir el fan-out multi-bot (se deja como seguimiento).
- No tocar specs de comportamiento (`skip_specs: true`).

## Decisions

- **Destino `7.0.0.12` estable vs `7.0.1.2` pre-release:** se elige estable por ciclo de releases ASF (pre-releases solo usuarios avanzados, sin soporte). Alternativa descartada: `7.0.1.2` traería `SteamAllowedPorts`, swagger y optimizaciones, pero a costa de inestabilidad.
- **Versión plugin `2.0.1.0` (tercer dígito) vs `2.1.0.0` (segundo):** se elige patch por historial del repo (fixes/compat usan tercer dígito) y semver (sin features). `2.1.0.0` queda reservado para funcionalidad nueva.
- **Actualización vía submódulo git:** `git -C ArchiSteamFarm fetch + checkout 7.0.0.12` y `git add ArchiSteamFarm`, en lugar de editar archivos de ASF. Preserva `Directory.Packages.props` centralizado de ASF.

## Risks / Trade-offs

- [Submódulo desincronizado en CI] → Verificar `git submodule status` y build `DebugFast`/`Debug`/`Release` según `AGENTS.md`.
- [Terceros esperan `2.1.0.0`] → Mitigación: documentar en proposal que `2.0.1.0` es lo recomendado; cambiar a `2.1.0.0` es trivial si el owner lo prefiere.
- [Fan-out sin `GetProxyAccess`] → No se toca en este change; anotado como riesgo abierto para futuro change.
