@echo off
rem Builds MarsTown in Release and opens the game on the project it remembers (or this folder the first time).
rem Pass another folder as the first argument to look at a different project.
setlocal
cd /d "%~dp0"

dotnet build src\MarsTown.Game\MarsTown.Game.csproj -c Release --nologo -v q
if errorlevel 1 (
    echo.
    echo Build failed.
    pause
    exit /b 1
)

if "%~1"=="" (
    dotnet run --project src\MarsTown.Game\MarsTown.Game.csproj -c Release --no-build
) else (
    dotnet run --project src\MarsTown.Game\MarsTown.Game.csproj -c Release --no-build -- "%~1"
)
if errorlevel 1 (
    echo.
    echo MarsTown exited with an error.
    pause
    exit /b 1
)
endlocal
