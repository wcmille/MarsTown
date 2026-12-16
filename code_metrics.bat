@echo off
setlocal
echo.
echo  ===========================================================
echo   Code metrics - churn + cyclomatic complexity vs coverage
echo  ===========================================================
echo.

set "TARGET_DIR=%~dp0"
if "%TARGET_DIR:~-1%"=="\" set "TARGET_DIR=%TARGET_DIR:~0,-1%"
cd /d "%TARGET_DIR%"

"C:\GitProjects\CodeMetrics\venv\Scripts\python.exe" "C:\GitProjects\CodeMetrics\code_metrics.py" --repo "%TARGET_DIR%" --out-dir "%TARGET_DIR%\dev_tools" --lang csharp %*

if "%~1"=="" pause
