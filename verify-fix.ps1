# PowerShell script to verify the .NET project compatibility fix

Write-Host "=== TRON Cold Wallet Project Compatibility Verification ===" -ForegroundColor Green
Write-Host ""

# Check .NET version
Write-Host "Checking .NET version..." -ForegroundColor Yellow
try {
    $dotnetVersion = dotnet --version
    Write-Host "✓ .NET Version: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "✗ .NET not found or not accessible" -ForegroundColor Red
    exit 1
}

Write-Host ""

# Verify project target frameworks
Write-Host "Verifying project target frameworks..." -ForegroundColor Yellow

$projects = @(
    @{Path="src/TronColdWallet/TronColdWallet.csproj"; Expected="net8.0-windows"; Name="Main WPF App"},
    @{Path="src/TronColdWallet.Core/TronColdWallet.Core.csproj"; Expected="net8.0"; Name="Core Library"},
    @{Path="src/TronColdWallet.Crypto/TronColdWallet.Crypto.csproj"; Expected="net8.0"; Name="Crypto Library"},
    @{Path="tests/TronColdWallet.Tests/TronColdWallet.Tests.csproj"; Expected="net8.0-windows"; Name="Test Project"}
)

foreach ($project in $projects) {
    if (Test-Path $project.Path) {
        $content = Get-Content $project.Path -Raw
        if ($content -match "<TargetFramework>($($project.Expected))</TargetFramework>") {
            Write-Host "✓ $($project.Name): $($project.Expected)" -ForegroundColor Green
        } else {
            Write-Host "✗ $($project.Name): Target framework mismatch" -ForegroundColor Red
        }
    } else {
        Write-Host "✗ $($project.Name): Project file not found" -ForegroundColor Red
    }
}

Write-Host ""

# Test package restore
Write-Host "Testing package restore..." -ForegroundColor Yellow
try {
    $restoreOutput = dotnet restore --verbosity quiet 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Package restore successful" -ForegroundColor Green
    } else {
        Write-Host "✗ Package restore failed:" -ForegroundColor Red
        Write-Host $restoreOutput -ForegroundColor Red
    }
} catch {
    Write-Host "✗ Package restore error: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""

# Test build
Write-Host "Testing solution build..." -ForegroundColor Yellow
try {
    $buildOutput = dotnet build --configuration Release --verbosity quiet 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Solution build successful" -ForegroundColor Green
    } else {
        Write-Host "✗ Solution build failed:" -ForegroundColor Red
        Write-Host $buildOutput -ForegroundColor Red
    }
} catch {
    Write-Host "✗ Build error: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "=== Verification Complete ===" -ForegroundColor Green
