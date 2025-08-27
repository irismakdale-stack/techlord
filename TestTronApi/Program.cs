using System;
using System.Net.Http;
using System.Threading.Tasks;

Console.WriteLine("Testing TronGrid API endpoints...");

using var httpClient = new HttpClient();
httpClient.BaseAddress = new Uri("https://api.trongrid.io");
httpClient.DefaultRequestHeaders.Add("User-Agent", "TronColdWalletSync/1.0");

var testAddress = "TG3XXyExBkPp9nzdajDZsozEu4BkaSJozs";

// Test endpoints one by one
await TestEndpoint(httpClient, $"/v1/accounts/{testAddress}", "Account Info");
await TestEndpoint(httpClient, $"/v1/accounts/{testAddress}/transactions?limit=10&only_confirmed=true", "TRX Transactions");
await TestEndpoint(httpClient, $"/v1/accounts/{testAddress}/transactions/trc20?limit=10&only_confirmed=true", "TRC20 Transactions");
await TestEndpoint(httpClient, $"/v1/accounts/{testAddress}/resources", "Account Resources");

Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();

static async Task TestEndpoint(HttpClient httpClient, string endpoint, string description)
{
    try
    {
        Console.WriteLine($"\n=== Testing {description} ===");
        Console.WriteLine($"URL: https://api.trongrid.io{endpoint}");

        var response = await httpClient.GetAsync(endpoint);
        var content = await response.Content.ReadAsStringAsync();

        Console.WriteLine($"Status: {response.StatusCode}");
        Console.WriteLine($"Content Length: {content.Length}");

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"ERROR Response: {content}");
        }
        else
        {
            Console.WriteLine($"SUCCESS - First 200 chars: {content.Substring(0, Math.Min(200, content.Length))}...");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"EXCEPTION: {ex.Message}");
    }
}
