using System;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using TronColdWalletSync.Services;

Console.WriteLine("Testing TRON Sync Services...");

try
{
    // Create logger
    using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
    var logger = loggerFactory.CreateLogger<TronApiService>();

    // Create HTTP client
    using var httpClient = new HttpClient();

    // Create service
    var tronApiService = new TronApiService(httpClient, logger);

    Console.WriteLine("Services created successfully!");

    // Test with a known TRON address
    var testAddress = "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs";
    Console.WriteLine($"Testing with address: {testAddress}");

    var accountInfo = await tronApiService.GetAccountInfoAsync(testAddress);
    Console.WriteLine($"Account info retrieved: TRX Balance = {accountInfo.Balances.TrxBalanceFormatted}");

    Console.WriteLine("Test completed successfully!");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}

Console.WriteLine("Press any key to exit...");
Console.ReadKey();
