@echo off
cd /d "%~dp0"
echo Building TRON Transaction Broadcaster...
echo.

REM Clean previous builds
if exist "bin\Release" rmdir /s /q "bin\Release"
if exist "obj\Release" rmdir /s /q "obj\Release"

REM Build the application
"C:\Program Files\dotnet\dotnet.exe" build TronTransactionBroadcaster.csproj --configuration Release --verbosity minimal

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ✅ Build successful!
    echo.
    echo Executable location:
    echo %CD%\bin\Release\net8.0-windows\TronTransactionBroadcaster.exe
    echo.
    echo Sample transaction file:
    echo %CD%\sample-transaction.json
    echo.
    echo Documentation:
    echo %CD%\README.md
    echo %CD%\USAGE_GUIDE.md
    echo.
) else (
    echo.
    echo ❌ Build failed!
    echo Check the error messages above.
    echo.
)

pause
