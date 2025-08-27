# TRON Cold Wallet Sync

**Online companion application for TRON Cold Wallet blockchain synchronization**

## Overview

The TRON Cold Wallet Sync is a secure online companion application designed to bridge the gap between your air-gapped TRON Cold Wallet and the blockchain. It allows you to synchronize wallet balances and transaction history while maintaining complete security isolation - **no private keys are ever handled or requested**.

## Key Features

### 🔐 **Security First**
- **No Private Keys**: Only works with public wallet addresses
- **Read-Only Access**: Cannot perform transactions or access sensitive data
- **Air-Gap Compatible**: Exports data for offline import into cold wallet

### 🌐 **Blockchain Connectivity**
- **Real-Time Data**: Connects to TRON network via TronGrid APIs
- **Complete History**: Retrieves full transaction history for TRX and TRC20 tokens
- **Balance Tracking**: Current balances for TRX and all detected tokens
- **Resource Monitoring**: Energy and bandwidth usage tracking

### 📊 **Comprehensive Data Export**
- **JSON Format**: Cold wallet compatible export format
- **Transaction Details**: Complete transaction data with confirmations
- **Token Support**: Full TRC20 token support including USDT
- **Batch Export**: Export multiple wallets simultaneously

### 🎯 **User-Friendly Interface**
- **Simple Setup**: Easy wallet address import
- **Progress Tracking**: Real-time sync progress indicators
- **Status Monitoring**: Clear status updates and error handling
- **Export Management**: Organized file export with suggested naming

## Installation & Setup

### Prerequisites
- .NET 9.0 Runtime
- Windows 10/11 (WPF application)
- Internet connection for blockchain synchronization

### Quick Start

1. **Download & Run**
   ```bash
   dotnet run --project TronColdWalletSync.App
   ```

2. **Add Wallet Addresses**
   - Enter TRON wallet addresses (public addresses only)
   - Optionally add TronGrid API key for higher rate limits

3. **Synchronize Data**
   - Click "Sync Selected" or "Sync All" to retrieve blockchain data
   - Monitor progress in real-time

4. **Export for Cold Wallet**
   - Choose export location
   - Export individual wallets or combined data
   - Import JSON files into your cold wallet application

## Usage Guide

### Adding Wallets
1. Enter a valid TRON address (starts with 'T', 34 characters)
2. Click "Add Wallet"
3. The application will verify the address and show basic balance info

### Synchronization Process
1. **Select Wallet**: Choose a wallet from the list
2. **Start Sync**: Click "Sync Selected" or "Sync All"
3. **Monitor Progress**: Watch the progress bar and status messages
4. **Review Results**: Check transaction count and balance updates

### Data Export
1. **Set Export Path**: Choose where to save exported files
2. **Export Options**:
   - **Single Wallet**: Export selected wallet data
   - **Multiple Wallets**: Export all synced wallets in one file
3. **File Format**: JSON files compatible with cold wallet import

### API Configuration
- **Optional**: Add TronGrid Pro API key for higher rate limits
- **Free Tier**: Works without API key with standard rate limits
- **Pro Features**: Faster sync, higher request limits

## Export Data Format

The application exports data in a standardized JSON format:

```json
{
  "walletAddress": "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs",
  "exportedAt": "2024-01-15T10:30:00Z",
  "version": "1.0",
  "balances": {
    "trxBalance": 1000000,
    "trxBalanceFormatted": 1.0,
    "tokenBalances": [
      {
        "contractAddress": "TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t",
        "symbol": "USDT",
        "balance": "1000000",
        "balanceFormatted": 1.0,
        "decimals": 6
      }
    ]
  },
  "transactions": [
    {
      "txId": "abc123...",
      "timestamp": 1705312200000,
      "fromAddress": "T...",
      "toAddress": "T...",
      "amount": "1000000",
      "type": "TriggerSmartContract",
      "direction": "Incoming",
      "confirmed": true
    }
  ],
  "resources": {
    "energy": 50000,
    "energyLimit": 100000,
    "bandwidth": 5000,
    "bandwidthLimit": 10000
  }
}
```

## Integration with Cold Wallet

### Import Process
1. **Export from Sync App**: Use the sync application to export wallet data
2. **Transfer to Cold System**: Copy JSON files to your air-gapped system
3. **Import to Cold Wallet**: Use the cold wallet's import functionality
4. **Verify Data**: Review imported balances and transaction history

### Supported Data Types
- ✅ TRX transfers (incoming/outgoing)
- ✅ TRC20 token transfers (USDT, etc.)
- ✅ Current balances (TRX and tokens)
- ✅ Account resources (energy/bandwidth)
- ✅ Transaction confirmations and status
- ✅ Transaction fees and resource usage

## Security Considerations

### What This Application Does
- ✅ Reads public blockchain data
- ✅ Connects to TRON network APIs
- ✅ Exports transaction history
- ✅ Validates wallet addresses

### What This Application NEVER Does
- ❌ Handles private keys
- ❌ Signs transactions
- ❌ Accesses wallet files
- ❌ Stores sensitive data
- ❌ Performs blockchain transactions

### Best Practices
1. **Verify Addresses**: Always double-check wallet addresses before adding
2. **Secure Export**: Store exported files securely
3. **Regular Sync**: Sync regularly to keep data current
4. **API Key Security**: Keep TronGrid API keys secure if used

## Troubleshooting

### Common Issues

**"Invalid TRON address format"**
- Ensure address starts with 'T' and is exactly 34 characters
- Check for typos or extra spaces

**"Failed to get account info"**
- Check internet connection
- Verify the address exists on TRON network
- Try again after a few moments

**"Sync failed"**
- Check TronGrid API status
- Verify API key if using one
- Check rate limits

**"Export failed"**
- Ensure export directory exists and is writable
- Check available disk space
- Verify file permissions

### Rate Limits
- **Free API**: 100 requests per second
- **Pro API**: Higher limits with API key
- **Automatic Retry**: Built-in retry logic for rate limit handling

## Technical Details

### Architecture
- **Core Library**: Data models and business logic
- **Services Layer**: API communication and data processing
- **WPF Application**: User interface and interaction
- **Dependency Injection**: Clean architecture with DI container

### APIs Used
- **TronGrid**: Primary TRON network API
- **Account Info**: `/v1/accounts/{address}`
- **Transactions**: `/v1/accounts/{address}/transactions`
- **TRC20 Data**: `/v1/accounts/{address}/transactions/trc20`

### Performance
- **Concurrent Sync**: Multiple wallets synced simultaneously
- **Progress Tracking**: Real-time progress updates
- **Error Handling**: Robust error handling and recovery
- **Memory Efficient**: Optimized for large transaction histories

## Support

For issues, questions, or feature requests related to the TRON Cold Wallet Sync application, please refer to the main cold wallet documentation or create an issue in the project repository.

---

**Version**: 1.0  
**Compatibility**: TRON Cold Wallet v1.0+  
**License**: Same as main cold wallet project  
**Last Updated**: January 2024
