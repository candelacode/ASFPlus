# Registro de cambios

Todos los cambios notables de este proyecto se documentarán en este archivo.

El formato está basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.0.0/),
y este proyecto se adhiere a [Semantic Versioning](https://semver.org/lang/es/).

## [Unreleased]

## [1.0.0.1] - 2026-12-13

### Corregido
- Los items explícitamente no-tradeables se excluyen de las ofertas de forwarding y se registran en el log. Si no queda ningún item tradeable, no se envía oferta. Evita el error `(26)` de Steam que tumbaba la oferta entera cuando un solo item no era tradeable.

## [1.0.0.0] - 2026-12-13

### Añadido
- Lanzamiento público inicial bajo `candelacode/ASFPlus`.
- API REST de gestión de bots (`/Api/BotManager`): activar, desactivar, consultar estado y listar bots.
- API de configuración de bots (`/Api/BotConfig`): plantillas, creación desde plantilla, estado (`Configured`/`Zipped`/`NotConfigured`, sin rutas del servidor), inspección y actualización de preferencias de level-up.
- Forwarding de items de CS al master: scan al iniciar sesión y tras trade offers, opt-in por `SendCSItems`.
- Comando `CRAFTBADGE` (alias `CRAFTBADGES`, `CB`): craftea badges crafteables.
- Comandos `SETINVPRIVACY`/`INVPRIVACY` y `SETGAMEDETAILSPRIVACY`/`GAMEDETAILSPRIVACY`: privacidad de inventario y detalles de juego.
- Comando `ADDFRIEND`: invita un SteamID como amigo desde un bot.
- Auto-actualización vía GitHub releases (assets `ASFPlus-V7.zip`/`ASFPlus-V6.zip`).

[Unreleased]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.1...HEAD
[1.0.0.1]: https://github.com/candelacode/ASFPlus/compare/v1.0.0.0...v1.0.0.1
[1.0.0.0]: https://github.com/candelacode/ASFPlus/releases/tag/v1.0.0.0
