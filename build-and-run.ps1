# TRON Cold Wallet - Build and Run Script
# This script builds and runs the TRON Cold Wallet application with the wallet unlock fix

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "TRON Cold Wallet - Build and Run Script" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Check if .NET 8 SDK is installed
Write-Host "Checking .NET 8 SDK installation..." -ForegroundColor Yellow
try {
    $dotnetVersion = dotnet --version
    Write-Host "✓ .NET SDK Version: $dotnetVersion" -ForegroundColor Green
    
    # Check if it's .NET 8 or higher
    $version = [Version]$dotnetVersion
    if ($version.Major -lt 8) {
        Write-Host "⚠️  Warning: .NET 8.0 or higher is required. Current version: $dotnetVersion" -ForegroundColor Red
        Write-Host "Please download and install .NET 8.0 SDK from: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
        pause
        exit 1
    }
} catch {
    Write-Host "❌ .NET SDK not found!" -ForegroundColor Red
    Write-Host "Please download and install .NET 8.0 SDK from: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    pause
    exit 1
}

Write-Host ""

# Navigate to the project directory
$projectPath = ".\src\TronColdWallet"
Write-Host "Navigating to project directory: $projectPath" -ForegroundColor Yellow

if (-not (Test-Path $projectPath)) {
    Write-Host "❌ Project directory not found: $projectPath" -ForegroundColor Red
    pause
    exit 1
}

Set-Location $projectPath

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
dotnet clean --configuration Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Clean failed!" -ForegroundColor Red
    pause
    exit 1
}

Write-Host "✓ Clean completed successfully" -ForegroundColor Green
Write-Host ""

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Package restore failed!" -ForegroundColor Red
    pause
    exit 1
}

Write-Host "✓ Package restore completed successfully" -ForegroundColor Green
Write-Host ""

# Build the application
Write-Host "Building the application (Release configuration)..." -ForegroundColor Yellow
dotnet build --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed!" -ForegroundColor Red
    Write-Host "Please check the build errors above and fix any issues." -ForegroundColor Yellow
    pause
    exit 1
}

Write-Host "✓ Build completed successfully" -ForegroundColor Green
Write-Host ""

# Check if executable exists
$exePath = ".\bin\Release\net8.0-windows\win-x64\TronColdWallet.exe"
if (-not (Test-Path $exePath)) {
    # Try alternative path
    $exePath = ".\bin\Release\net8.0-windows\TronColdWallet.exe"
    if (-not (Test-Path $exePath)) {
        Write-Host "❌ Executable not found in expected locations!" -ForegroundColor Red
        Write-Host "Looking for TronColdWallet.exe..." -ForegroundColor Yellow
        $foundExe = Get-ChildItem -Path ".\bin" -Name "TronColdWallet.exe" -Recurse -ErrorAction SilentlyContinue
        if ($foundExe) {
            $exePath = ".\bin\" + $foundExe
            Write-Host "Found executable at: $exePath" -ForegroundColor Green
        } else {
            Write-Host "❌ Could not locate TronColdWallet.exe" -ForegroundColor Red
            pause
            exit 1
        }
    }
}

Write-Host "✓ Executable found at: $exePath" -ForegroundColor Green
Write-Host ""

# Copy appsettings.json if it exists
if (Test-Path "..\..\appsettings.json") {
    $targetPath = Split-Path $exePath -Parent
    Copy-Item "..\..\appsettings.json" -Destination $targetPath -Force
    Write-Host "✓ Copied appsettings.json to output directory" -ForegroundColor Green
} elseif (Test-Path ".\appsettings.json") {
    $targetPath = Split-Path $exePath -Parent
    Copy-Item ".\appsettings.json" -Destination $targetPath -Force
    Write-Host "✓ Copied appsettings.json to output directory" -ForegroundColor Green
} else {
    Write-Host "⚠️  appsettings.json not found - the app will use default settings" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "BUILD SUCCESSFUL!" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "The wallet unlock fix has been applied:" -ForegroundColor Green
Write-Host "• Replaced legacy VB.NET InputBox with native WPF dialogs" -ForegroundColor White
Write-Host "• Removed Microsoft.VisualBasic dependency" -ForegroundColor White
Write-Host "• Enhanced password security with PasswordBox controls" -ForegroundColor White
Write-Host "• Fixed 'Method requires System.Windows.Forms' error" -ForegroundColor White
Write-Host ""

# Ask if user wants to run the application
$runApp = Read-Host "Do you want to run the application now? (y/n)"
if ($runApp -eq "y" -or $runApp -eq "Y" -or $runApp -eq "yes" -or $runApp -eq "Yes") {
    Write-Host ""
    Write-Host "Starting TRON Cold Wallet..." -ForegroundColor Yellow
    Write-Host "The application will start shortly. Test the wallet unlock functionality!" -ForegroundColor Green
    Write-Host ""
    
    # Run the application
    Start-Process -FilePath $exePath -WorkingDirectory (Split-Path $exePath -Parent)
    
    Write-Host "✓ Application started successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "TESTING INSTRUCTIONS:" -ForegroundColor Cyan
    Write-Host "1. Create or load a wallet" -ForegroundColor White
    Write-Host "2. Try to unlock the wallet with your password" -ForegroundColor White
    Write-Host "3. Verify that the new WPF password dialog appears" -ForegroundColor White
    Write-Host "4. Check that no 'System.Windows.Forms' errors occur" -ForegroundColor White
    Write-Host ""
} else {
    Write-Host ""
    Write-Host "Application built successfully but not started." -ForegroundColor Yellow
    Write-Host "To run manually, execute: $exePath" -ForegroundColor White
}

Write-Host ""
Write-Host "Build location: $exePath" -ForegroundColor Cyan
Write-Host "Build completed at: $(Get-Date)" -ForegroundColor Gray

# Return to original directory
Set-Location ..\..

Write-Host ""
Write-Host "Press any key to exit..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")