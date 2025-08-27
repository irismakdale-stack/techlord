# Test script to verify balance functionality
Write-Host "Testing Balance Functionality..." -ForegroundColor Green

# Get the data directory
$dataDir = "src\TronColdWallet\bin\Debug\net8.0-windows\win-x64\Data"

# Check if wallet exists
if (Test-Path "$dataDir\wallet.dat") {
    Write-Host "Wallet file exists" -ForegroundColor Green

    # Create a test balance file for the wallet
    $testAddress = "TTestAddress123456789012345678901234567890"
    $balanceFile = "$dataDir\balance_$testAddress.json"

    $balanceData = @{
        walletAddress = $testAddress
        trxBalance = 150.75
        usdtBalance = 300.25
        lastUpdated = (Get-Date).ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        isManual = $true
        lastVerifiedBlock = 12345678
    } | ConvertTo-Json -Depth 10

    # Write balance file
    $balanceData | Out-File -FilePath $balanceFile -Encoding UTF8
    Write-Host "Created test balance file: $balanceFile" -ForegroundColor Green

    # Display the content
    Write-Host "Balance file content:" -ForegroundColor Yellow
    Get-Content $balanceFile | Write-Host

    Write-Host "Test balance data created successfully!" -ForegroundColor Green
    Write-Host "You can now test if the balance displays in the UI." -ForegroundColor Cyan
} else {
    Write-Host "No wallet file found. Create a wallet first." -ForegroundColor Red
}

# List all files in data directory
Write-Host "Data directory contents:" -ForegroundColor Yellow
Get-ChildItem $dataDir | Format-Table Name, Length, LastWriteTime
