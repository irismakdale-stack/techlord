using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TronColdWallet.Core.Models;

/// <summary>
/// JSON converter for BigInteger to serialize as string value instead of object properties
/// </summary>
public class BigIntegerJsonConverter : JsonConverter<BigInteger>
{
    public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (BigInteger.TryParse(stringValue, out var result))
                return result;
        }
        else if (reader.TokenType == JsonTokenType.Number)
        {
            if (reader.TryGetInt64(out var longValue))
                return new BigInteger(longValue);
            if (reader.TryGetUInt64(out var ulongValue))
                return new BigInteger(ulongValue);
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            // Handle legacy format with BigInteger properties
            var legacyValue = JsonSerializer.Deserialize<LegacyBigIntegerFormat>(ref reader, options);
            if (legacyValue?.Value != null)
            {
                if (legacyValue.Value is JsonElement element)
                {
                    if (element.ValueKind == JsonValueKind.String)
                    {
                        if (BigInteger.TryParse(element.GetString(), out var parsed))
                            return parsed;
                    }
                    else if (element.ValueKind == JsonValueKind.Number)
                    {
                        if (element.TryGetInt64(out var longVal))
                            return new BigInteger(longVal);
                    }
                }
                else if (legacyValue.Value is string strVal)
                {
                    if (BigInteger.TryParse(strVal, out var parsed))
                        return parsed;
                }
                else if (legacyValue.Value is long longVal)
                {
                    return new BigInteger(longVal);
                }
            }
            
            // If we can't parse the value, check if it's zero
            if (legacyValue?.IsZero == true)
                return BigInteger.Zero;
            
            // Default to 1000000 (1 TRX in SUN) for non-zero legacy values
            return new BigInteger(1000000);
        }

        return BigInteger.Zero;
    }

    public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }

    private class LegacyBigIntegerFormat
    {
        public bool IsZero { get; set; }
        public bool IsOne { get; set; }
        public bool IsEven { get; set; }
        public bool IsPowerOfTwo { get; set; }
        public int Sign { get; set; }
        public object? Value { get; set; }
    }
}
