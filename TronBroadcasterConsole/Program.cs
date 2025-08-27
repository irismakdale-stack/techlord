using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace TronBroadcasterConsole
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("🚀 TRON Transaction Broadcaster Console");
            Console.WriteLine("=====================================");
            Console.WriteLine();

            try
            {
                // Get transaction file path
                string filePath;
                if (args.Length > 0)
                {
                    filePath = args[0];
                }
                else
                {
                    Console.Write("Enter path to transaction JSON file: ");
                    filePath = Console.ReadLine()?.Trim('"') ?? "";
                }

                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    Console.WriteLine("❌ File not found. Please provide a valid transaction file path.");
                    Console.WriteLine("Example: TronBroadcasterConsole.exe \"C:\\path\\to\\transaction.json\"");
                    return;
                }

                Console.WriteLine($"📁 Loading transaction file: {filePath}");
                
                // Read and parse transaction file
                var jsonContent = await File.ReadAllTextAsync(filePath);
                var transactionFile = JsonConvert.DeserializeObject<TransactionFile>(jsonContent);

                if (transactionFile?.BroadcastData == null)
                {
                    Console.WriteLine("❌ Invalid transaction file: Missing broadcastData field");
                    return;
                }

                Console.WriteLine("✅ Transaction file loaded successfully");
                Console.WriteLine($"📋 Transaction ID: {transactionFile.Transaction?.TxId ?? "N/A"}");
                Console.WriteLine($"📅 Exported At: {transactionFile.ExportedAt}");
                Console.WriteLine($"📊 Broadcast Data Length: {transactionFile.BroadcastData.Length} characters");
                Console.WriteLine();

                Console.Write("🌐 Broadcast this transaction to TRON mainnet? (y/N): ");
                var confirm = Console.ReadLine()?.ToLower();
                
                if (confirm != "y" && confirm != "yes")
                {
                    Console.WriteLine("❌ Broadcast cancelled by user");
                    return;
                }

                Console.WriteLine("🚀 Broadcasting transaction...");
                
                // Broadcast transaction
                var result = await BroadcastTransaction(transactionFile.BroadcastData);
                
                if (result.Success)
                {
                    Console.WriteLine("✅ Transaction broadcast successful!");
                    Console.WriteLine($"📋 Transaction Hash: {result.TxId}");
                    Console.WriteLine($"🔗 View on TronScan: https://tronscan.org/#/transaction/{result.TxId}");
                }
                else
                {
                    Console.WriteLine("❌ Transaction broadcast failed!");
                    Console.WriteLine($"Error: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
            }

            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        static async Task<BroadcastResult> BroadcastTransaction(string broadcastData)
        {
            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            try
            {
                // Try primary endpoint first
                var primaryUrl = "https://api.trongrid.io/wallet/broadcasthex";
                var requestData = new { transaction = broadcastData };
                var jsonRequest = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                Console.WriteLine("📡 Sending to TronGrid API...");
                var response = await httpClient.PostAsync(primaryUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<dynamic>(responseContent);
                    if (result?.result == true && result?.txid != null)
                    {
                        return new BroadcastResult { Success = true, TxId = result.txid };
                    }
                    else
                    {
                        var errorCode = result?.code?.ToString() ?? "UNKNOWN";
                        var errorMessage = result?.message?.ToString() ?? "Unknown error";
                        return new BroadcastResult { Success = false, ErrorMessage = $"{errorCode}: {errorMessage}" };
                    }
                }
                else
                {
                    return new BroadcastResult { Success = false, ErrorMessage = $"HTTP {response.StatusCode}: {responseContent}" };
                }
            }
            catch (Exception ex)
            {
                return new BroadcastResult { Success = false, ErrorMessage = ex.Message };
            }
        }
    }

    public class TransactionFile
    {
        [JsonProperty("transaction")]
        public TransactionData? Transaction { get; set; }

        [JsonProperty("broadcastData")]
        public string? BroadcastData { get; set; }

        [JsonProperty("exportedAt")]
        public DateTime ExportedAt { get; set; }
    }

    public class TransactionData
    {
        [JsonProperty("txId")]
        public string? TxId { get; set; }
    }

    public class BroadcastResult
    {
        public bool Success { get; set; }
        public string? TxId { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
