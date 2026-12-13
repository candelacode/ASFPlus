# Tasks

## 1. Actualizar ASF a 7.0.0.12 estable

- [x] 1.1 Mover el submódulo `ArchiSteamFarm` al tag `7.0.0.12` y registrar el gitlink, verificando con `git -C ArchiSteamFarm describe --tags` que devuelve `7.0.0.12`
- [x] 1.2 Verificar que `ArchiSteamFarm/Directory.Build.props` declara `<Version>7.0.0.12</Version>`

## 2. Bumpear versión del plugin

- [x] 2.1 Subir `<Version>` en `Directory.Build.props` de `2.0.0.0` a `2.0.1.0` y verificar con `Select-String` que solo esa línea cambió

## 3. Verificación de compatibilidad

- [x] 3.1 Compilar en `DebugFast` (`dotnet build -c DebugFast -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo`) y verificar build OK
- [x] 3.2 Compilar en `Debug` para analizadores y verificar build OK
- [x] 3.3 Ejecutar tests (`dotnet test ASFPlus.Tests -c Debug -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --filter TestCategory!=Manual --nologo`) y verificar que pasan
- [x] 3.4 Compilar en `Release` (`dotnet build -c Release -p:ContinuousIntegrationBuild=true -p:UseAppHost=false --nologo`) y verificar warnings-as-errors OK
