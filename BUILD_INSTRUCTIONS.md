# Build and Test Instructions for Wallet Unlock Fix

## Prerequisites

1. **Windows PC** (Windows 10/11 recommended)
2. **.NET 8.0 SDK** - Download from [Microsoft .NET Download](https://dotnet.microsoft.com/download/dotnet/8.0)
3. **Git** (optional, if you want to clone/pull changes)

## Quick Start - Automated Build

### Option 1: PowerShell Script (Recommended)
1. Right-click on `build-and-run.ps1` in the project root
2. Select "Run with PowerShell"
3. Follow the on-screen prompts

### Option 2: Batch File
1. Double-click `build-and-run.bat` in the project root
2. The script will build and run the application automatically

## Manual Build Instructions

If you prefer to build manually or the scripts don't work:

### Step 1: Open Command Prompt or PowerShell
```cmd
# Navigate to the project directory
cd path\to\your\project\src\TronColdWallet
```

### Step 2: Verify .NET Installation
```cmd
dotnet --version
```
Should show version 8.0 or higher.

### Step 3: Clean Previous Builds
```cmd
dotnet clean --configuration Release
```

### Step 4: Restore NuGet Packages
```cmd
dotnet restore
```

### Step 5: Build the Application
```cmd
dotnet build --configuration Release
```

### Step 6: Run the Application
```cmd
dotnet run --configuration Release
```

Or find the executable at:
```
bin\Release\net8.0-windows\win-x64\TronColdWallet.exe
```

## Testing the Wallet Unlock Fix

Once the application is running:

### 1. Create or Load a Wallet
- If you don't have a wallet, create a new one first
- If you have an existing wallet file, load it

### 2. Test Wallet Unlock
- Click the "Unlock Wallet" button or menu option
- **NEW**: You should see a proper WPF password dialog (not the old VB.NET InputBox)
- Enter your wallet password
- Verify that no "Method requires System.Windows.Forms" error occurs

### 3. Expected Behavior
✅ **BEFORE FIX**: Error message "Failed to unlock wallet: Method requires System.Windows.Forms"
✅ **AFTER FIX**: Clean WPF password dialog with proper password masking

### 4. Additional Testing
- Test password confirmation dialogs (when changing passwords)
- Test transaction creation dialogs
- Verify all input dialogs now use the new WPF interface

## Troubleshooting

### Build Errors
1. **"dotnet command not found"**
   - Install .NET 8.0 SDK from Microsoft
   - Restart your command prompt after installation

2. **"Project file not found"**
   - Make sure you're in the `src\TronColdWallet` directory
   - Verify the `TronColdWallet.csproj` file exists

3. **"Package restore failed"**
   - Check your internet connection
   - Try running `dotnet nuget locals all --clear` to clear package cache

### Runtime Errors
1. **"Application failed to start"**
   - Make sure you're running on Windows
   - Verify .NET 8.0 runtime is installed

2. **"Configuration file not found"**
   - The app will work with default settings
   - Copy `appsettings.json` to the output directory if needed

## What Was Fixed

The wallet unlock fix included:

1. **Replaced Legacy Components**:
   - Removed `Microsoft.VisualBasic.Interaction.InputBox`
   - Created native WPF `PasswordInputDialog`
   - Created native WPF `TextInputDialog`

2. **Enhanced Security**:
   - Password inputs now use secure `PasswordBox` controls
   - Proper password masking and validation

3. **Improved Reliability**:
   - Removed dependency on legacy VB.NET components
   - Native WPF integration eliminates compatibility issues

4. **Better User Experience**:
   - Consistent styling with the application theme
   - Proper modal dialog behavior
   - Better keyboard navigation and focus management

## Files Modified
- `src/TronColdWallet/Services/DialogService.cs` - Updated to use new WPF dialogs
- `src/TronColdWallet/TronColdWallet.csproj` - Removed Microsoft.VisualBasic dependency

## Files Added
- `src/TronColdWallet/Dialogs/PasswordInputDialog.xaml`
- `src/TronColdWallet/Dialogs/PasswordInputDialog.xaml.cs`
- `src/TronColdWallet/Dialogs/TextInputDialog.xaml`
- `src/TronColdWallet/Dialogs/TextInputDialog.xaml.cs`

## Support

If you encounter any issues:
1. Check the build output for specific error messages
2. Verify all prerequisites are installed
3. Try the manual build steps if automated scripts fail
4. Check the application logs in the `Logs` directory for runtime errors