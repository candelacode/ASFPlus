@echo off
set PLUGIN_NAME=ASFPlusPlugin

rem download submodule
if not exist ArchiSteamFarm\ArchiSteamFarm (git submodule update --init)

if [%1]==[] goto noarg
rem update submodule to required tag, if specified...
git submodule foreach "git fetch origin; git checkout %1;"
goto continue
:noarg
rem ...otherwise update submodule to latest tag
git submodule foreach "git fetch origin; git checkout $(git rev-list --tags --max-count=1);"
:continue
rem print what version we are building for
git submodule foreach "git describe --tags;"

rem wipe out old build
if exist out rmdir /Q /S out

rem release generic version
dotnet publish -c "Release" -o "out/generic" "/p:LinkDuringPublish=false"

mkdir .\out\%PLUGIN_NAME%
copy .\out\generic\%PLUGIN_NAME%.dll .\out\%PLUGIN_NAME%
rem comment section below (downto :zip label) if you don't want to include documentation
if not exist README.md (goto zip)
where /q pandoc.exe
if ERRORLEVEL 1 (
  copy README.md .\out\%PLUGIN_NAME%
  goto zip
) else (
  pandoc  --metadata title="%PLUGIN_NAME%" -V title="" --standalone --columns 2000 -f gfm -t html --embed-resources -c https://raw.githubusercontent.com/CatPoweredPlugins/github.css/refs/heads/main/github-pandoc.css -o .\out\%PLUGIN_NAME%\README.html README.md
)
:zip
7z a -tzip -mx7 .\out\%PLUGIN_NAME%.zip .\out\%PLUGIN_NAME%
rmdir /Q /S out\%PLUGIN_NAME%
