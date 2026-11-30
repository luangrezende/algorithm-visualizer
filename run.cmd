@echo off
rem Builds the web app and opens it at http://localhost:5269 (Ctrl+C stops the server).
cd /d "%~dp0"
dotnet build src\AlgorithmVisualizer.Web -v q --nologo
if errorlevel 1 (
    echo Build failed. Fix the errors above and run again.
    pause
    exit /b 1
)
start "" http://localhost:5269
dotnet run --project src\AlgorithmVisualizer.Web --launch-profile http --no-build
