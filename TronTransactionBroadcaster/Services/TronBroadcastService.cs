using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using TronTransactionBroadcaster.Models;

namespace TronTransactionBroadcaster.Services
{
    /// <summary>
    /// Service for broadcasting TRON transactions to the mainnet
    /// </summary>
    public class TronBroadcastService
    {
        private readonly HttpClient _httpClient;
        private readonly List<string> _endpoints;
        private readonly ConfigurationService _configService;
        private readonly AppConfiguration _config;
        private int _currentEndpointIndex = 0;

        public TronBroadcastService()
        {
            _configService = new ConfigurationService();
            _config = _configService.GetConfiguration();

            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(_config.Application.RequestTimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("User-Agent", _config.Application.UserAgent);

            // Add API key header if configured
            if (_config.TronGrid.UseAuthentication && !string.IsNullOrWhiteSpace(_config.TronGrid.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Add("TRON-PRO-API-KEY", _config.TronGrid.ApiKey);
            }

            // List of TRON broadcast endpoints (primary and fallbacks)
            var baseUrl = _config.TronGrid.BaseUrl.TrimEnd('/');
            _endpoints = new List<string>
            {
                $"{baseUrl}/wallet/broadcasthex",           // Primary: Official TronGrid
                $"{baseUrl}/wallet/broadcasttransaction"   // Fallback: Alternative format
            };
        }

        /// <summary>
        /// Broadcasts a transaction using the hex-encoded broadcast data
        /// </summary>
        /// <param name="broadcastData">Hex-encoded transaction data</param>
        /// <returns>Broadcast response</returns>
        public async Task<BroadcastResponse> BroadcastTransactionAsync(string broadcastData)
        {
            if (string.IsNullOrWhiteSpace(broadcastData))
                throw new ArgumentException("Broadcast data cannot be null or empty", nameof(broadcastData));

            // Clean the broadcast data (remove any whitespace or prefixes)
            var cleanHexData = CleanHexData(broadcastData);

            System.Diagnostics.Debug.WriteLine($"Original broadcast data length: {broadcastData.Length}");
            System.Diagnostics.Debug.WriteLine($"Cleaned hex data length: {cleanHexData.Length}");
            System.Diagnostics.Debug.WriteLine($"Cleaned hex data (first 100 chars): {cleanHexData.Substring(0, Math.Min(100, cleanHexData.Length))}");

            // Validate that this is a proper protobuf-encoded TRON transaction
            if (!IsValidTronTransaction(cleanHexData))
            {
                return new BroadcastResponse
                {
                    Result = false,
                    Code = "INVALID_TRANSACTION_FORMAT",
                    Message = $"TRANSACTION FORMAT ERROR: The transaction data is not in the correct protobuf format expected by TronGrid API.\n\n" +
                             $"Expected: TRON transactions must be protobuf-encoded and start with '0A'\n" +
                             $"Received: Transaction starts with '{cleanHexData.Substring(0, Math.Min(4, cleanHexData.Length))}'\n" +
                             $"Length: {cleanHexData.Length} characters\n\n" +
                             $"SOLUTION: Your cold wallet is exporting transactions in an incompatible format. " +
                             $"Please check your cold wallet settings and ensure it exports transactions in standard TRON protobuf format. " +
                             $"The transaction should be the complete signed transaction hex that can be directly broadcast to the TRON network."
                };
            }

            // Try primary endpoint first (broadcasthex)
            try
            {
                var result = await BroadcastWithHexEndpoint(cleanHexData);
                System.Diagnostics.Debug.WriteLine($"Primary endpoint result: Success={result.Result}, TxId={result.TxId}");
                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Primary endpoint failed: {ex.Message}");

                // If primary fails, try fallback endpoint
                try
                {
                    var fallbackResult = await BroadcastWithTransactionEndpoint(cleanHexData);
                    System.Diagnostics.Debug.WriteLine($"Fallback endpoint result: Success={fallbackResult.Result}, TxId={fallbackResult.TxId}");
                    return fallbackResult;
                }
                catch (Exception fallbackEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Fallback endpoint failed: {fallbackEx.Message}");

                    // If both fail, return error response
                    return new BroadcastResponse
                    {
                        Result = false,
                        Code = "BROADCAST_ERROR",
                        Message = $"Failed to broadcast transaction. Primary error: {ex.Message}. Fallback error: {fallbackEx.Message}"
                    };
                }
            }
        }

        /// <summary>
        /// Broadcasts using the /wallet/broadcasthex endpoint (simpler format)
        /// </summary>
        private async Task<BroadcastResponse> BroadcastWithHexEndpoint(string hexData)
        {
            var endpoint = _endpoints[0]; // broadcasthex endpoint

            // Ensure hex data is properly formatted (no 0x prefix, uppercase)
            var cleanHex = hexData.ToUpper();
            if (cleanHex.StartsWith("0X"))
            {
                cleanHex = cleanHex.Substring(2);
            }

            // TronGrid broadcasthex expects exactly this format according to official docs
            var requestData = new { transaction = cleanHex };
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Add proper headers for TronGrid API
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

            // Add debug logging
            System.Diagnostics.Debug.WriteLine($"Broadcasting to: {endpoint}");
            System.Diagnostics.Debug.WriteLine($"Request data: {json}");
            System.Diagnostics.Debug.WriteLine($"Hex data length: {cleanHex.Length}");

            var response = await _httpClient.PostAsync(endpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"Response status: {response.StatusCode}");
            System.Diagnostics.Debug.WriteLine($"Response content: {responseContent}");

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"HTTP {response.StatusCode}: {responseContent}");
            }

            // Parse the response according to TronGrid API specification
            var broadcastResponse = JsonConvert.DeserializeObject<BroadcastResponse>(responseContent);

            // Validate the response structure
            if (broadcastResponse == null)
            {
                throw new Exception("Received null response from TronGrid API");
            }

            return broadcastResponse;
        }

        /// <summary>
        /// Broadcasts using the /wallet/broadcasttransaction endpoint (full transaction format)
        /// </summary>
        private async Task<BroadcastResponse> BroadcastWithTransactionEndpoint(string hexData)
        {
            var endpoint = _endpoints[1]; // broadcasttransaction endpoint

            try
            {
                // For broadcasttransaction, we need to provide raw_data_hex and signature
                // Since we have the complete signed transaction hex, we'll try to use it directly
                var cleanHex = hexData.ToUpper();
                if (cleanHex.StartsWith("0X"))
                {
                    cleanHex = cleanHex.Substring(2);
                }

                // Try the same format as broadcasthex first
                var requestData = new { transaction = cleanHex };
                var json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

                System.Diagnostics.Debug.WriteLine($"Fallback broadcasting to: {endpoint}");
                System.Diagnostics.Debug.WriteLine($"Fallback request data: {json}");

                var response = await _httpClient.PostAsync(endpoint, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"Fallback response status: {response.StatusCode}");
                System.Diagnostics.Debug.WriteLine($"Fallback response content: {responseContent}");

                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException($"HTTP {response.StatusCode}: {responseContent}");
                }

                var broadcastResponse = JsonConvert.DeserializeObject<BroadcastResponse>(responseContent);
                if (broadcastResponse == null)
                {
                    throw new Exception("Received null response from TronGrid fallback API");
                }

                return broadcastResponse;
            }
            catch (Exception ex)
            {
                throw new Exception($"Fallback endpoint failed: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Cleans hex data by removing common prefixes and whitespace
        /// </summary>
        private string CleanHexData(string hexData)
        {
            if (string.IsNullOrWhiteSpace(hexData))
                return string.Empty;

            // Remove whitespace
            var cleaned = hexData.Trim().Replace(" ", "").Replace("\n", "").Replace("\r", "").Replace("\t", "");

            // Remove common hex prefixes
            if (cleaned.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring(2);

            // Ensure it's valid hex (only contains 0-9, A-F)
            if (!IsValidHex(cleaned))
                throw new ArgumentException("Invalid hex data format");

            return cleaned.ToUpper();
        }

        /// <summary>
        /// Validates that the hex data represents a proper TRON protobuf transaction
        /// </summary>
        private bool IsValidTronTransaction(string hexData)
        {
            if (string.IsNullOrWhiteSpace(hexData))
                return false;

            // TRON transactions are protobuf-encoded and should start with 0A
            // This is the protobuf field tag for the first field (raw_data)
            if (!hexData.StartsWith("0A", StringComparison.OrdinalIgnoreCase))
            {
                System.Diagnostics.Debug.WriteLine($"Invalid TRON transaction: does not start with 0A (starts with: {hexData.Substring(0, Math.Min(4, hexData.Length))})");
                return false;
            }

            // Basic length check - TRON transactions are typically at least 100 bytes
            if (hexData.Length < 200) // 100 bytes = 200 hex characters
            {
                System.Diagnostics.Debug.WriteLine($"Invalid TRON transaction: too short ({hexData.Length} chars)");
                return false;
            }

            // Check if it's valid hex
            if (!IsValidHex(hexData))
            {
                System.Diagnostics.Debug.WriteLine("Invalid TRON transaction: contains invalid hex characters");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Validates if a string contains only valid hex characters
        /// </summary>
        private bool IsValidHex(string hex)
        {
            if (string.IsNullOrEmpty(hex))
                return false;

            return hex.All(c => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f'));
        }

        /// <summary>
        /// Gets the transaction explorer URL for a given transaction ID
        /// </summary>
        /// <param name="txId">Transaction ID</param>
        /// <returns>URL to view the transaction on TronScan</returns>
        public string GetTransactionExplorerUrl(string txId)
        {
            if (string.IsNullOrWhiteSpace(txId))
                return string.Empty;

            return $"https://tronscan.org/#/transaction/{txId}";
        }

        /// <summary>
        /// Gets the current API configuration status
        /// </summary>
        /// <returns>Information about API key configuration</returns>
        public string GetApiKeyStatus()
        {
            if (_config.TronGrid.UseAuthentication && !string.IsNullOrWhiteSpace(_config.TronGrid.ApiKey))
            {
                return $"Using TronGrid Pro API with authentication (Key: {_config.TronGrid.ApiKey.Substring(0, Math.Min(8, _config.TronGrid.ApiKey.Length))}...)";
            }
            else if (_config.TronGrid.UseAuthentication && string.IsNullOrWhiteSpace(_config.TronGrid.ApiKey))
            {
                return "Authentication enabled but no API key configured";
            }
            else
            {
                return "Using free TronGrid API (no authentication)";
            }
        }

        /// <summary>
        /// Disposes the HTTP client
        /// </summary>
        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}
