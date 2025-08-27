# TRON Transaction Broadcaster - Complete Usage Guide

## 🎯 **Overview**

The TRON Transaction Broadcaster is a standalone Windows application that allows you to broadcast signed TRON transactions to the mainnet using the official TronGrid API. This application is designed to work with transaction files exported from the TRON Cold Wallet.

## 🔧 **System Requirements**

- **Operating System**: Windows 10 or later
- **.NET Runtime**: .NET 8.0 or later
- **Internet Connection**: Required for API access to TronGrid
- **Memory**: Minimum 100MB RAM
- **Storage**: 50MB free disk space

## 📋 **Features**

### ✅ **100% Free Broadcasting**
- Uses official TronGrid API (`api.trongrid.io`)
- No API keys required
- No subscription fees or usage limits
- Production-ready reliability

### ✅ **Multiple API Endpoints**
- **Primary**: `https://api.trongrid.io/wallet/broadcasthex`
- **Fallback**: `https://api.trongrid.io/wallet/broadcasttransaction`
- Automatic failover between endpoints

### ✅ **Comprehensive Error Handling**
- Clear error messages for all failure scenarios
- Detailed technical information for debugging
- User-friendly explanations of common issues

### ✅ **Transaction Explorer Integration**
- Direct links to TronScan for transaction verification
- Automatic URL generation for successful broadcasts

## 🚀 **Step-by-Step Usage**

### **Step 1: Export Transaction from Cold Wallet**
1. Open your TRON Cold Wallet application
2. Create and sign a transaction
3. Click "Export Transaction" 
4. Save the JSON file (e.g., `transaction-7aae9407.json`)

### **Step 2: Launch the Broadcaster**
1. Run `TronTransactionBroadcaster.exe`
2. The application window will open with the main interface

### **Step 3: Load Transaction File**
1. Click the **"Browse..."** button
2. Select your exported transaction JSON file
3. The application will automatically parse and display transaction details:
   - Transaction ID
   - Export timestamp
   - Broadcast data preview

### **Step 4: Review Transaction Details**
Verify the displayed information:
- **Transaction ID**: Unique identifier for your transaction
- **Exported At**: When the transaction was exported from cold wallet
- **Broadcast Data**: Hex-encoded transaction data (truncated for display)

### **Step 5: Broadcast Transaction**
1. Click **"Broadcast Transaction to TRON Mainnet"**
2. The application will:
   - Send the transaction to TronGrid API
   - Display real-time status updates
   - Show detailed results

### **Step 6: View Results**
The results panel will show:
- ✅ **Success**: Transaction hash and TronScan link
- ❌ **Failure**: Error code and detailed explanation

## 📄 **Transaction File Format**

The application expects JSON files with this structure:

```json
{
  "transaction": {
    "txId": "transaction_id_here",
    "fromAddress": "sender_address",
    "toAddress": "recipient_address",
    "amount": { ... },
    "signature": "signature_data",
    "isSigned": true
  },
  "broadcastData": "hex_encoded_transaction_data",
  "exportedAt": "2024-08-20T15:30:00.000Z",
  "version": "1.0"
}
```

## ⚠️ **Error Codes and Solutions**

### **Common Error Codes**

| Error Code | Description | Solution |
|------------|-------------|----------|
| `SIGERROR` | Invalid signature | Re-sign transaction in cold wallet |
| `CONTRACT_VALIDATE_ERROR` | Contract validation failed | Check transaction parameters |
| `BANDWITH_ERROR` | Insufficient bandwidth | Wait or use different account |
| `ENERGY_NOT_ENOUGH` | Insufficient energy | Add energy to account |
| `DUP_TRANSACTION_ERROR` | Transaction already broadcast | Transaction was already sent |
| `TAPOS_ERROR` | Reference block error | Transaction may be expired |
| `TRANSACTION_EXPIRATION_ERROR` | Transaction expired | Create new transaction |
| `SERVER_BUSY` | Network busy | Try again in a few minutes |

### **File Format Errors**

- **"Failed to parse transaction file"**: Invalid JSON format
- **"Transaction file does not contain broadcast data"**: Missing broadcastData field
- **"Invalid hex data format"**: Corrupted broadcast data

## 🔒 **Security Notes**

### **What This Application Does**
- ✅ Broadcasts pre-signed transactions only
- ✅ Uses HTTPS encryption for all API calls
- ✅ Connects only to official TRON Foundation endpoints

### **What This Application Does NOT Do**
- ❌ Handle or store private keys
- ❌ Sign transactions
- ❌ Access your wallet files
- ❌ Send data to third-party services

## 🌐 **API Information**

### **Primary Endpoint**
- **URL**: `https://api.trongrid.io/wallet/broadcasthex`
- **Method**: POST
- **Format**: `{"transaction": "hex_string"}`
- **Rate Limits**: Reasonable for normal usage
- **Reliability**: Official TRON Foundation API

### **Fallback Endpoint**
- **URL**: `https://api.trongrid.io/wallet/broadcasttransaction`
- **Method**: POST
- **Format**: Full transaction object
- **Used when**: Primary endpoint fails

## 🛠️ **Troubleshooting**

### **Application Won't Start**
- Ensure .NET 8.0 runtime is installed
- Check Windows compatibility (Windows 10+)
- Run as administrator if needed

### **Cannot Load Transaction File**
- Verify file is valid JSON format
- Ensure file was exported from TRON Cold Wallet
- Check file permissions

### **Broadcast Fails**
- Verify internet connection
- Check if transaction is already broadcast
- Ensure transaction hasn't expired
- Try again after a few minutes

### **API Connection Issues**
- Check firewall settings
- Verify DNS resolution for `api.trongrid.io`
- Try using different network connection

## 📞 **Support**

### **Self-Help Resources**
1. Check error messages in the results panel
2. Review this usage guide
3. Verify transaction file format
4. Test internet connectivity

### **Common Solutions**
- **Restart the application** for temporary issues
- **Re-export transaction** if file is corrupted
- **Wait and retry** if network is busy
- **Check TronScan** to verify if transaction was actually broadcast

## 🔄 **Version Information**

- **Current Version**: 1.0.0
- **Last Updated**: August 2024
- **Compatibility**: TRON Cold Wallet v1.0+
- **API Version**: TronGrid v1.0

---

## 📝 **Quick Reference**

### **File Extensions**
- Transaction files: `.json`
- Supported formats: JSON only

### **Network**
- **Mainnet Only**: This application broadcasts to TRON mainnet
- **Testnet**: Not supported (use separate testnet tools)

### **Limits**
- **File Size**: Up to 10MB transaction files
- **API Calls**: No artificial limits (respects TronGrid rate limits)
- **Concurrent Broadcasts**: One at a time per application instance

---

*This application is designed for production use with real TRON transactions. Always verify transaction details before broadcasting.*
