# TRON Cold Wallet

A secure, offline cold storage wallet specifically designed for TRC20 USDT transactions on the TRON blockchain.

## Features

- **Complete Offline Operation**: All sensitive operations performed without internet connectivity
- **TRC20 USDT Support**: Specialized support for USDT tokens on the TRON network
- **Secure Key Management**: Industry-standard cryptographic practices for key generation and storage
- **Transaction Signing**: Offline transaction creation and signing with export capabilities
- **Portable Design**: Runs from external drives with VeraCrypt encryption support
- **Windows Desktop GUI**: Intuitive interface for wallet and transaction management

## Security Features

- Offline key generation using cryptographically secure random number generation
- Private keys never leave the offline environment
- Secure memory handling with automatic cleanup
- Transaction signing without network exposure
- Encrypted wallet storage with user-defined passwords

## Project Structure

```
TronColdWallet/
├── src/
│   ├── TronColdWallet/           # Main WPF application
│   ├── TronColdWallet.Core/      # Core business logic
│   └── TronColdWallet.Crypto/    # Cryptographic operations
├── tests/
│   └── TronColdWallet.Tests/     # Comprehensive test suite
├── docs/                         # Documentation
└── assets/                       # Application resources
```

## Building the Application

### Prerequisites

- .NET 8.0 SDK or later
- Windows 10/11 (for WPF support)
- Visual Studio 2022 or Visual Studio Code

### Build Instructions

1. Clone or extract the application to your desired location
2. Open a command prompt in the project root directory
3. Restore dependencies:
   ```
   dotnet restore
   ```
4. Build the solution:
   ```
   dotnet build --configuration Release
   ```
5. Publish as a single executable:
   ```
   dotnet publish src/TronColdWallet/TronColdWallet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```

## Usage

### First Time Setup

1. Launch the application from your secure, offline environment
2. Create a new wallet or import an existing one
3. Securely backup your wallet file and recovery phrase
4. Store the backup in a separate secure location

### Creating Transactions

1. Open your wallet in the application
2. Navigate to "Send Transaction"
3. Enter recipient address and USDT amount
4. Review transaction details
5. Sign the transaction offline
6. Export the signed transaction for broadcasting

### Security Best Practices

- Always run the application in an offline environment
- Use a dedicated computer that never connects to the internet
- Store wallet files on encrypted external drives
- Keep multiple backups of your wallet and recovery phrases
- Verify all transaction details before signing

## License

This software is provided as-is for educational and personal use. Users are responsible for their own security practices and fund safety.

## Support

For technical issues or questions, please refer to the documentation in the `docs/` directory.
