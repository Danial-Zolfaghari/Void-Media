@echo off
setlocal
pushd "%~dp0"

echo Building VOID-Audio Setup.exe...
echo.

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-setup.ps1" %*
if errorlevel 1 (
    echo.
    echo ERROR: Setup build failed.
    popd
    pause
    exit /b 1
)

echo.
echo Setup build completed successfully.
popd
pause
exit /b 0
