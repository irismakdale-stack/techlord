@echo off
REM TRON Cold Wallet - Build and Run Script (Batch Version)

echo ==========================================
echo TRON Cold Wallet - Build and Run Script
echo ==========================================
echo.

REM Check if .NET is installed
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: .NET SDK not found!
    echo Please download and install .NET 8.0 SDK from: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo .NET SDK found
echo.

REM Navigate to project directory
cd /d "%~dp0src\TronColdWallet"

if not exist "TronColdWallet.csproj" (
    echo ERROR: Project file not found!
    pause
    exit /b 1
)

echo Building TRON Cold Wallet...
echo.

REM Clean and build
dotnet clean --configuration Release
dotnet restore
dotnet build --configuration Release --no-restore

if %errorlevel% neq 0 (
    echo.
    echo ERROR: Build failed!
    pause
    exit /b 1
)

echo.
echo BUILD SUCCESSFUL!
echo.
echo The wallet unlock fix has been applied:
echo - Fixed 'Method requires System.Windows.Forms' error
echo - Replaced legacy dialogs with native WPF dialogs
echo - Enhanced security and reliability
echo.

REM Look for the executable
set "exe_path=bin\Release\net8.0-windows\win-x64\TronColdWallet.exe"
if not exist "%exe_path%" (
    set "exe_path=bin\Release\net8.0-windows\TronColdWallet.exe"
)

if exist "%exe_path%" (
    echo Starting application...
    start "" "%exe_path%"
    echo.
    echo Application started! Test the wallet unlock functionality.
) else (
    echo ERROR: Executable not found!
    dir bin\Release /s /b | findstr TronColdWallet.exe
)

echo.
pause