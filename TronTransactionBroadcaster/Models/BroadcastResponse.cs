using Newtonsoft.Json;

namespace TronTransactionBroadcaster.Models
{
    /// <summary>
    /// Represents the response from TRON broadcast API
    /// </summary>
    public class BroadcastResponse
    {
        [JsonProperty("result")]
        public bool Result { get; set; }

        [JsonProperty("txid")]
        public string? TxId { get; set; }

        [JsonProperty("code")]
        public string? Code { get; set; }

        [JsonProperty("message")]
        public string? Message { get; set; }

        [JsonProperty("transaction")]
        public object? Transaction { get; set; }

        /// <summary>
        /// Indicates if the broadcast was successful
        /// According to TronGrid API docs: result=true means success, code should be empty or "SUCCESS"
        /// </summary>
        public bool IsSuccess => Result && (string.IsNullOrEmpty(Code) || Code == "SUCCESS");

        /// <summary>
        /// Gets a user-friendly error message
        /// </summary>
        public string GetErrorMessage()
        {
            if (IsSuccess)
                return string.Empty;

            if (!string.IsNullOrEmpty(Message))
                return Message;

            return Code switch
            {
                "SIGERROR" => "Invalid signature - the transaction signature is incorrect",
                "CONTRACT_VALIDATE_ERROR" => "Contract validation failed - check transaction parameters",
                "BANDWITH_ERROR" => "Insufficient bandwidth for this transaction",
                "ENERGY_NOT_ENOUGH" => "Insufficient energy for smart contract execution",
                "ACCOUNT_RESOURCE_INSUFFICIENT" => "Account has insufficient resources",
                "VALIDATE_SIGNATURE_ERROR" => "Signature validation failed",
                "DUP_TRANSACTION_ERROR" => "Duplicate transaction - this transaction has already been broadcast",
                "TAPOS_ERROR" => "Transaction reference block error - transaction may be expired",
                "TOO_BIG_TRANSACTION_ERROR" => "Transaction size exceeds maximum limit",
                "TRANSACTION_EXPIRATION_ERROR" => "Transaction has expired",
                "SERVER_BUSY" => "TRON network is busy, please try again later",
                "NO_CONNECTION" => "No connection to TRON network",
                "NOT_ENOUGH_EFFECTIVE_CONNECTION" => "Not enough effective connections to TRON network",
                _ => $"Unknown error: {Code}"
            };
        }
    }
}
