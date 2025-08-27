# Build Instructions for TRON Cold Wallet

## Prerequisites

### Development Environment

- **Operating System**: Windows 10/11 or Windows Server 2019/2022
- **.NET SDK**: .NET 8.0 SDK or later
- **IDE**: Visual Studio 2022 (recommended) or Visual Studio Code
- **Git**: For source code management

### Required Tools

1. **.NET 8.0 SDK**
   ```bash
   # Download from: https://dotnet.microsoft.com/download/dotnet/8.0
   # Verify installation:
   dotnet --version
   ```

2. **Visual Studio 2022** (Optional but recommended)
   - Workloads: .NET desktop development
   - Components: Windows 10/11 SDK

3. **Git**
   ```bash
   # Download from: https://git-scm.com/downloads
   # Verify installation:
   git --version
   ```

## Building the Application

### 1. Clone the Repository

```bash
git clone <repository-url>
cd cold-wallet
```

### 2. Restore Dependencies

```bash
# Restore NuGet packages for all projects
dotnet restore
```

### 3. Build the Solution

#### Debug Build
```bash
dotnet build --configuration Debug
```

#### Release Build
```bash
dotnet build --configuration Release
```

### 4. Run Tests

```bash
# Run all tests
dotnet test

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test project
dotnet test tests/TronColdWallet.Tests/
```

### 5. Publish Application

#### Self-Contained Executable
```bash
dotnet publish src/TronColdWallet/TronColdWallet.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:PublishReadyToRun=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/
```

#### Framework-Dependent
```bash
dotnet publish src/TronColdWallet/TronColdWallet.csproj \
  -c Release \
  -r win-x64 \
  --self-contained false \
  -o publish/
```

## Project Structure

```
TronColdWallet/
├── src/
│   ├── TronColdWallet/              # Main WPF application
│   ├── TronColdWallet.Core/         # Core business logic
│   └── TronColdWallet.Crypto/       # Cryptographic operations
├── tests/
│   └── TronColdWallet.Tests/        # Unit and integration tests
├── docs/                            # Documentation
├── assets/                          # Application resources
├── TronColdWallet.sln              # Solution file
├── README.md                        # Project overview
├── BUILD.md                         # This file
└── LICENSE                          # License information
```

## Dependencies

### Production Dependencies

#### TronColdWallet.Core
- **TronDotNet** (2.6.0): TRON blockchain operations
- **Nethereum.HdWallet** (5.0.0): HD wallet functionality
- **Newtonsoft.Json** (13.0.3): JSON serialization
- **Microsoft.Extensions.Logging.Abstractions** (8.0.0): Logging

#### TronColdWallet.Crypto
- **NBitcoin** (7.0.37): Bitcoin cryptography (SECP256K1)
- **BouncyCastle.Cryptography** (2.4.0): Additional cryptographic functions
- **Microsoft.Extensions.Logging.Abstractions** (8.0.0): Logging

#### TronColdWallet (Main Application)
- **Microsoft.Extensions.DependencyInjection** (8.0.0): Dependency injection
- **Microsoft.Extensions.Logging** (8.0.0): Logging framework
- **Microsoft.Extensions.Configuration** (8.0.0): Configuration management
- **Serilog** (3.1.1): Structured logging

### Development Dependencies

- **Microsoft.NET.Test.Sdk** (17.8.0): Test framework
- **xunit** (2.6.1): Unit testing framework
- **FluentAssertions** (6.12.0): Assertion library
- **Moq** (4.20.69): Mocking framework
- **coverlet.collector** (6.0.0): Code coverage

## Build Configurations

### Debug Configuration

- **Optimizations**: Disabled
- **Debug Symbols**: Full
- **Preprocessor Directives**: DEBUG, TRACE
- **Output**: `bin/Debug/net8.0-windows/`

### Release Configuration

- **Optimizations**: Enabled
- **Debug Symbols**: Portable PDB
- **Preprocessor Directives**: TRACE
- **Output**: `bin/Release/net8.0-windows/`
- **Ready to Run**: Enabled for better startup performance

## Packaging

### Creating Distribution Package

1. **Build Release Version**
   ```bash
   dotnet publish src/TronColdWallet/TronColdWallet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/
   ```

2. **Copy Documentation**
   ```bash
   copy docs\*.md dist\
   copy README.md dist\
   copy LICENSE dist\
   ```

3. **Create Assets Folder**
   ```bash
   mkdir dist\Assets
   copy assets\*.* dist\Assets\
   ```

4. **Generate Checksums**
   ```bash
   # PowerShell
   Get-FileHash dist\TronColdWallet.exe -Algorithm SHA256 > dist\checksums.txt
   ```

### Portable Installation

The application is designed to be portable:

1. **No Registry Dependencies**: All configuration stored in application directory
2. **Self-Contained**: Includes all required .NET runtime components
3. **External Drive Compatible**: Can run from USB drives or external storage
4. **No Installation Required**: Simply extract and run

## Security Considerations

### Build Environment Security

1. **Clean Environment**: Use clean, offline build environment
2. **Verified Dependencies**: Verify all NuGet package signatures
3. **Source Integrity**: Verify source code integrity before building
4. **Secure Storage**: Store build artifacts securely

### Code Signing (Optional)

```bash
# Sign the executable (requires code signing certificate)
signtool sign /f certificate.pfx /p password /t http://timestamp.digicert.com dist/TronColdWallet.exe
```

### Verification

```bash
# Verify the signed executable
signtool verify /pa dist/TronColdWallet.exe
```

## Troubleshooting

### Common Build Issues

#### Missing .NET SDK
```
Error: The command 'dotnet' is not recognized
```
**Solution**: Install .NET 8.0 SDK and ensure it's in PATH

#### Package Restore Failures
```
Error: Unable to load the service index for source
```
**Solution**: Check internet connection and NuGet configuration

#### Missing Windows SDK
```
Error: Windows SDK not found
```
**Solution**: Install Windows 10/11 SDK through Visual Studio Installer

#### Memory Issues During Build
```
Error: Insufficient memory
```
**Solution**: Close other applications, increase virtual memory

### Performance Optimization

#### Faster Builds
- Use `dotnet build --no-restore` if packages are already restored
- Use parallel builds: `dotnet build -m`
- Use incremental builds for development

#### Smaller Executables
- Use framework-dependent deployment if .NET runtime is available
- Enable assembly trimming (experimental): `-p:PublishTrimmed=true`
- Use compression: `-p:EnableCompressionInSingleFile=true`

## Continuous Integration

### GitHub Actions Example

```yaml
name: Build and Test

on: [push, pull_request]

jobs:
  build:
    runs-on: windows-latest
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
        
    - name: Restore dependencies
      run: dotnet restore
      
    - name: Build
      run: dotnet build --no-restore --configuration Release
      
    - name: Test
      run: dotnet test --no-build --configuration Release --verbosity normal
      
    - name: Publish
      run: dotnet publish src/TronColdWallet/TronColdWallet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/
      
    - name: Upload artifacts
      uses: actions/upload-artifact@v3
      with:
        name: TronColdWallet
        path: publish/
```

## Development Workflow

### Recommended Development Process

1. **Feature Development**
   - Create feature branch
   - Implement changes
   - Add/update tests
   - Update documentation

2. **Testing**
   - Run unit tests: `dotnet test`
   - Run integration tests
   - Manual testing on target platform

3. **Code Review**
   - Review code changes
   - Check security implications
   - Verify test coverage

4. **Release Preparation**
   - Update version numbers
   - Update documentation
   - Create release build
   - Generate checksums

### Version Management

Update version in project files:

```xml
<PropertyGroup>
  <AssemblyVersion>1.0.0.0</AssemblyVersion>
  <FileVersion>1.0.0.0</FileVersion>
  <Version>1.0.0</Version>
</PropertyGroup>
```

## Support

For build-related issues:

1. **Check Prerequisites**: Ensure all required tools are installed
2. **Clean Build**: Try `dotnet clean` followed by `dotnet build`
3. **Update Tools**: Ensure latest versions of .NET SDK and tools
4. **Documentation**: Check project documentation for specific requirements
5. **Community**: Seek help from the development community

Remember to always build and test in a secure, offline environment for production releases.
