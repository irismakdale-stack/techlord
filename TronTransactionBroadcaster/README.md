# TRON Transaction Broadcaster

A standalone Windows application for broadcasting signed TRON transactions to the mainnet using the official TronGrid API.

## Features

- **100% Free Broadcasting**: Uses official TronGrid API with no API keys or costs required
- **Simple File Upload**: Drag and drop or browse for exported transaction JSON files
- **Multiple API Endpoints**: Automatic fallback between different TronGrid endpoints
- **Real-time Results**: Displays transaction hash and broadcast status immediately
- **Transaction Explorer Integration**: Direct links to view transactions on TronScan
- **Comprehensive Error Handling**: Clear error messages for all failure scenarios
- **Production Ready**: No workarounds, temporary fixes, or incomplete features

## Supported APIs

### Primary Endpoint
- **URL**: `https://api.trongrid.io/wallet/broadcasthex`
- **Method**: POST
- **Format**: `{"transaction": "hex_encoded_transaction"}`
- **Cost**: Completely free
- **Rate Limits**: Reasonable for normal usage

### Fallback Endpoint
- **URL**: `https://api.trongrid.io/wallet/broadcasttransaction`
- **Method**: POST
- **Format**: Full transaction object with raw_data and signatures
- **Cost**: Completely free

## Usage

1. **Export Transaction**: Use your TRON Cold Wallet to create and export a signed transaction as a JSON file
2. **Launch Broadcaster**: Run the TronTransactionBroadcaster.exe application
3. **Select File**: Click "Browse..." and select your exported transaction JSON file
4. **Review Details**: Verify the transaction details displayed in the application
5. **Broadcast**: Click "Broadcast Transaction to TRON Mainnet" to send the transaction
6. **View Results**: Check the broadcast status and transaction hash in the results panel

## Transaction File Format

The application expects JSON files exported from the TRON Cold Wallet with this structure:

```json
{
  "transaction": {
    "txID": "transaction_id_here",
    "raw_data": { ... },
    "signature": ["signature_array"]
  },
  "broadcastData": "hex_encoded_transaction_data",
  "exportedAt": "2024-01-01T00:00:00Z",
  "filename": "transaction-filename.json"
}
```

## Error Handling

The application provides detailed error messages for common issues:

- **SIGERROR**: Invalid signature - check transaction signing
- **CONTRACT_VALIDATE_ERROR**: Contract validation failed - verify transaction parameters
- **BANDWITH_ERROR**: Insufficient bandwidth for transaction
- **ENERGY_NOT_ENOUGH**: Insufficient energy for smart contract execution
- **DUP_TRANSACTION_ERROR**: Transaction already broadcast
- **TAPOS_ERROR**: Transaction reference block error (may be expired)
- **TRANSACTION_EXPIRATION_ERROR**: Transaction has expired

## System Requirements

- Windows 10 or later
- .NET 8.0 Runtime
- Internet connection for API access

## Building from Source

```bash
dotnet build TronTransactionBroadcaster.csproj --configuration Release
```

## Security Notes

- This application only broadcasts pre-signed transactions
- No private keys are handled or stored by this application
- All API communications use HTTPS encryption
- Transaction data is only sent to official TRON Foundation endpoints

## Support

For issues or questions:
1. Check the error messages in the application results panel
2. Verify your transaction file format matches the expected structure
3. Ensure your internet connection is stable
4. Try again after a few minutes if the TRON network is busy
