# TRON Cold Wallet - Fix Verification Script
# This script verifies that the wallet unlock fix has been properly applied

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "WALLET UNLOCK FIX - VERIFICATION SCRIPT" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

$verificationPassed = $true

# Check 1: Verify new dialog files exist
Write-Host "1. Checking for new WPF dialog files..." -ForegroundColor Yellow

$requiredFiles = @(
    "src\TronColdWallet\Dialogs\PasswordInputDialog.xaml",
    "src\TronColdWallet\Dialogs\PasswordInputDialog.xaml.cs",
    "src\TronColdWallet\Dialogs\TextInputDialog.xaml",
    "src\TronColdWallet\Dialogs\TextInputDialog.xaml.cs"
)

foreach ($file in $requiredFiles) {
    if (Test-Path $file) {
        Write-Host "   ✓ Found: $file" -ForegroundColor Green
    } else {
        Write-Host "   ❌ Missing: $file" -ForegroundColor Red
        $verificationPassed = $false
    }
}

Write-Host ""

# Check 2: Verify Microsoft.VisualBasic reference removed
Write-Host "2. Checking that Microsoft.VisualBasic dependency was removed..." -ForegroundColor Yellow

$projectFile = "src\TronColdWallet\TronColdWallet.csproj"
if (Test-Path $projectFile) {
    $content = Get-Content $projectFile -Raw
    if ($content -match "Microsoft\.VisualBasic") {
        Write-Host "   ❌ Microsoft.VisualBasic still referenced in project file" -ForegroundColor Red
        $verificationPassed = $false
    } else {
        Write-Host "   ✓ Microsoft.VisualBasic dependency removed" -ForegroundColor Green
    }
} else {
    Write-Host "   ❌ Project file not found: $projectFile" -ForegroundColor Red
    $verificationPassed = $false
}

Write-Host ""

# Check 3: Verify InputBox usage removed from DialogService
Write-Host "3. Checking that VB.NET InputBox usage was removed..." -ForegroundColor Yellow

$dialogService = "src\TronColdWallet\Services\DialogService.cs"
if (Test-Path $dialogService) {
    $content = Get-Content $dialogService -Raw
    if ($content -match "Microsoft\.VisualBasic\.Interaction\.InputBox") {
        Write-Host "   ❌ VB.NET InputBox still used in DialogService" -ForegroundColor Red
        $verificationPassed = $false
    } else {
        Write-Host "   ✓ VB.NET InputBox usage removed from DialogService" -ForegroundColor Green
    }
    
    # Check that new dialogs are being used
    if ($content -match "PasswordInputDialog" -and $content -match "TextInputDialog") {
        Write-Host "   ✓ New WPF dialogs are being used in DialogService" -ForegroundColor Green
    } else {
        Write-Host "   ❌ New WPF dialogs not found in DialogService" -ForegroundColor Red
        $verificationPassed = $false
    }
} else {
    Write-Host "   ❌ DialogService file not found: $dialogService" -ForegroundColor Red
    $verificationPassed = $false
}

Write-Host ""

# Check 4: Verify appsettings.json exists
Write-Host "4. Checking configuration file..." -ForegroundColor Yellow

$configFile = "src\TronColdWallet\appsettings.json"
if (Test-Path $configFile) {
    Write-Host "   ✓ Configuration file found: $configFile" -ForegroundColor Green
} else {
    Write-Host "   ❌ Configuration file missing: $configFile" -ForegroundColor Red
    $verificationPassed = $false
}

Write-Host ""

# Final result
Write-Host "===========================================" -ForegroundColor Cyan
if ($verificationPassed) {
    Write-Host "✅ VERIFICATION PASSED!" -ForegroundColor Green
    Write-Host "The wallet unlock fix has been successfully applied." -ForegroundColor Green
    Write-Host ""
    Write-Host "What was fixed:" -ForegroundColor White
    Write-Host "• Replaced VB.NET InputBox with native WPF dialogs" -ForegroundColor Gray
    Write-Host "• Removed problematic Microsoft.VisualBasic dependency" -ForegroundColor Gray
    Write-Host "• Enhanced password security with PasswordBox controls" -ForegroundColor Gray
    Write-Host "• Fixed 'Method requires System.Windows.Forms' error" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Ready to build and test!" -ForegroundColor Green
} else {
    Write-Host "❌ VERIFICATION FAILED!" -ForegroundColor Red
    Write-Host "Some issues were found. Please check the errors above." -ForegroundColor Red
}
Write-Host "===========================================" -ForegroundColor Cyan

Write-Host ""
Write-Host "Press any key to continue..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")