# TRON Cold Wallet User Guide

## Table of Contents

1. [Introduction](#introduction)
2. [Installation](#installation)
3. [First Time Setup](#first-time-setup)
4. [Creating a Wallet](#creating-a-wallet)
5. [Managing Your Wallet](#managing-your-wallet)
6. [Creating Transactions](#creating-transactions)
7. [Security Features](#security-features)
8. [Backup and Recovery](#backup-and-recovery)
9. [Troubleshooting](#troubleshooting)
10. [FAQ](#faq)

## Introduction

The TRON Cold Wallet is a secure, offline application designed specifically for storing and managing TRC20 USDT tokens on the TRON blockchain. It provides maximum security by operating completely offline, ensuring your private keys never touch the internet.

### Key Features

- **Complete Offline Operation**: All operations performed without internet connectivity
- **TRC20 USDT Support**: Specialized support for USDT tokens on TRON
- **HD Wallet Support**: BIP32/39/44 hierarchical deterministic wallets
- **Secure Key Storage**: AES-256 encryption with strong key derivation
- **Transaction Signing**: Offline transaction creation and signing
- **Portable Design**: Runs from external drives with encryption support

## Installation

### System Requirements

- **Operating System**: Windows 10/11 (64-bit)
- **RAM**: Minimum 4GB, Recommended 8GB
- **Storage**: 500MB free space
- **Network**: None (offline operation)

### Installation Steps

1. **Download**: Obtain the application from a trusted source
2. **Verify**: Check the application signature/hash
3. **Extract**: Extract to your desired location (preferably encrypted external drive)
4. **Run**: Execute `TronColdWallet.exe`

### Security Setup

1. **Offline Environment**: Ensure the computer is permanently offline
2. **Antivirus**: Add application folder to antivirus exclusions
3. **Firewall**: Block all network access for the application
4. **Updates**: Disable automatic updates

## First Time Setup

### Initial Launch

1. Launch the application
2. Review the security warnings
3. Confirm offline operation mode
4. Accept the terms and conditions

### Security Configuration

1. **Environment Check**: The application will check for:
   - Network connections (should be none)
   - Debuggers (should be none)
   - Virtual machines (warning if detected)

2. **Security Recommendations**: Review and implement suggested security measures

## Creating a Wallet

### New Wallet Creation

1. **Click "Create Wallet"** on the main screen
2. **Enter Wallet Details**:
   - Wallet Name: Choose a descriptive name
   - Description: Optional description
   - Password: Strong password (minimum 12 characters)
   - Confirm Password: Re-enter password

3. **Choose Wallet Type**:
   - **HD Wallet** (Recommended): Creates mnemonic phrase for recovery
   - **Simple Wallet**: Single private key wallet

4. **Backup Information**:
   - **Mnemonic Phrase**: Write down the 12-24 word phrase
   - **Private Key**: Note the private key (if applicable)
   - **Verification Code**: Record the backup verification code

5. **Confirm Creation**: Review all information and confirm

### Importing Existing Wallet

1. **Click "Import Wallet"**
2. **Choose Import Method**:
   - From Mnemonic Phrase
   - From Private Key
   - From Wallet File

3. **Enter Information**:
   - Provide the mnemonic phrase or private key
   - Set a new password for the wallet
   - Enter wallet name and description

4. **Verify Import**: Confirm the generated address matches expectations

## Managing Your Wallet

### Wallet Dashboard

The dashboard displays:
- **Wallet Address**: Your TRON address for receiving funds
- **Balance Information**: Current balances (when available)
- **Recent Activity**: Transaction history
- **Security Status**: Current security state

### Wallet Operations

#### Unlocking Your Wallet

1. Enter your wallet password
2. Click "Unlock Wallet"
3. Wallet remains unlocked until manually locked or application closed

#### Locking Your Wallet

1. Click "Lock Wallet" button
2. Wallet is automatically locked when application closes
3. Private keys are cleared from memory

#### Changing Password

1. Navigate to Security settings
2. Click "Change Password"
3. Enter current password
4. Enter new password (twice)
5. Confirm the change

## Creating Transactions

### USDT Transfer

1. **Navigate to Transactions**
2. **Click "Create Transaction"**
3. **Enter Transaction Details**:
   - Recipient Address: TRON address to send to
   - Amount: USDT amount to send
   - Fee Limit: Maximum TRX fee (default: 100 TRX)
   - Memo: Optional transaction note

4. **Review Transaction**:
   - Verify all details are correct
   - Check recipient address carefully
   - Confirm amount and fees

5. **Sign Transaction**:
   - Enter wallet password if prompted
   - Click "Sign Transaction"
   - Transaction is signed offline

6. **Export Transaction**:
   - Save signed transaction to file
   - Transfer file to online device for broadcasting

### TRX Transfer

Similar process to USDT, but:
- Select "TRX" as transaction type
- Lower default fees (1 TRX)
- No smart contract interaction

### Transaction Import/Export

#### Exporting Transactions

1. **After Signing**: Transaction is ready for export
2. **Choose Export Location**: Select secure USB drive
3. **File Format**: JSON format with all necessary data
4. **Verification**: Note the transaction hash for verification

#### Importing Transaction Data

1. **For Reference**: Import previously created transactions
2. **File Selection**: Choose transaction JSON file
3. **Verification**: Verify transaction details
4. **Status Update**: Update transaction status if needed

## Security Features

### Built-in Security Checks

- **Network Detection**: Warns if network connections detected
- **Environment Validation**: Checks for secure operating environment
- **Memory Protection**: Automatic clearing of sensitive data
- **File Encryption**: All sensitive files encrypted

### Security Audit

1. **Navigate to Security**
2. **Click "Run Security Audit"**
3. **Review Results**:
   - Security score (0-100)
   - Identified issues
   - Recommendations

4. **Implement Recommendations**: Follow suggested security improvements

### Password Strength

The application enforces strong passwords:
- Minimum 8 characters (12+ recommended)
- Mixed case letters
- Numbers and symbols
- No common passwords or patterns

## Backup and Recovery

### Creating Backups

#### Wallet Backup

1. **Navigate to Security**
2. **Click "Backup Wallet"**
3. **Choose Backup Location**: Secure external storage
4. **Enter Password**: Backup encryption password
5. **Verify Backup**: Test backup file integrity

#### Mnemonic Backup

1. **Physical Storage**: Write mnemonic phrase on paper
2. **Multiple Copies**: Create several copies
3. **Secure Storage**: Store in fireproof, waterproof containers
4. **Geographic Distribution**: Store copies in different locations

### Recovery Procedures

#### From Backup File

1. **Install Application**: On secure, offline computer
2. **Import Wallet**: Choose "Import from File"
3. **Select Backup**: Choose encrypted backup file
4. **Enter Password**: Backup decryption password
5. **Verify Recovery**: Confirm wallet address and functionality

#### From Mnemonic

1. **Import Wallet**: Choose "Import from Mnemonic"
2. **Enter Phrase**: Input 12-24 word mnemonic phrase
3. **Set Password**: Create new wallet password
4. **Verify Address**: Confirm generated address is correct

## Troubleshooting

### Common Issues

#### Application Won't Start

- **Check Requirements**: Verify system requirements
- **Antivirus**: Check if antivirus is blocking application
- **Permissions**: Ensure proper file permissions
- **Dependencies**: Verify .NET runtime is installed

#### Wallet Won't Unlock

- **Password**: Verify password is correct (case-sensitive)
- **File Corruption**: Check if wallet file is corrupted
- **Backup Recovery**: Try recovering from backup
- **Support**: Contact support if issue persists

#### Transaction Errors

- **Address Validation**: Verify recipient address format
- **Balance Check**: Ensure sufficient balance for transaction and fees
- **Network Data**: Verify reference block information is current
- **Fee Limits**: Check if fee limits are appropriate

### Error Messages

#### "Network Connection Detected"

- **Action**: Disconnect from internet
- **Verification**: Ensure no network adapters are active
- **Security**: Review network security settings

#### "Invalid Password"

- **Check**: Verify password is entered correctly
- **Caps Lock**: Check caps lock status
- **Recovery**: Use backup recovery if password is lost

#### "Transaction Validation Failed"

- **Review**: Check all transaction parameters
- **Address**: Verify recipient address is valid TRON address
- **Amount**: Ensure amount is positive and properly formatted
- **Fees**: Check fee limits are sufficient

## FAQ

### General Questions

**Q: Can I use this wallet online?**
A: No, this wallet is designed for offline use only. Using it online defeats the security purpose.

**Q: How do I check my balance?**
A: Balance checking requires online access. Use a separate online tool with your wallet address (view-only).

**Q: Can I recover my wallet if I forget the password?**
A: Only if you have the mnemonic phrase or an unencrypted backup. Passwords cannot be recovered.

### Security Questions

**Q: Is it safe to use on a virtual machine?**
A: While possible, dedicated hardware is recommended for maximum security.

**Q: How often should I create backups?**
A: Create backups immediately after wallet creation and after any significant changes.

**Q: What if my computer is compromised?**
A: If used properly offline, compromise risk is minimal. Always use dedicated, offline hardware.

### Technical Questions

**Q: What TRON network does this support?**
A: Mainnet only. Testnet support may be added in future versions.

**Q: Can I import wallets from other applications?**
A: Yes, if you have the private key or mnemonic phrase.

**Q: How do I broadcast signed transactions?**
A: Use an online TRON wallet or blockchain explorer to broadcast the exported transaction data.

## Support

For additional support:

- **Documentation**: Check the complete documentation in the `docs/` folder
- **Security Issues**: Report security concerns immediately
- **Bug Reports**: Document steps to reproduce any issues
- **Feature Requests**: Submit enhancement suggestions

Remember: Always test procedures with small amounts before using with significant funds.
