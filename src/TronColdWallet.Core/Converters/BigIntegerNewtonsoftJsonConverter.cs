using System;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TronColdWallet.Core.Models;

/// <summary>
/// Newtonsoft.Json converter for BigInteger to serialize as string value instead of object properties
/// </summary>
public class BigIntegerNewtonsoftJsonConverter : JsonConverter<BigInteger>
{
    public override BigInteger ReadJson(JsonReader reader, Type objectType, BigInteger existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.String)
        {
            var stringValue = reader.Value?.ToString();
            if (!string.IsNullOrEmpty(stringValue) && BigInteger.TryParse(stringValue, out var result))
                return result;
        }
        else if (reader.TokenType == JsonToken.Integer)
        {
            if (reader.Value is long longValue)
                return new BigInteger(longValue);
            if (reader.Value is int intValue)
                return new BigInteger(intValue);
        }
        else if (reader.TokenType == JsonToken.StartObject)
        {
            // Handle legacy format with BigInteger properties
            var obj = JObject.Load(reader);
            
            // Check if it's a zero value
            if (obj["isZero"]?.Value<bool>() == true)
                return BigInteger.Zero;
            
            // Try to extract value from various possible properties
            if (obj["value"] != null)
            {
                var valueToken = obj["value"];
                if (valueToken.Type == JTokenType.String)
                {
                    if (BigInteger.TryParse(valueToken.Value<string>(), out var parsed))
                        return parsed;
                }
                else if (valueToken.Type == JTokenType.Integer)
                {
                    return new BigInteger(valueToken.Value<long>());
                }
            }
            
            // Check for sign and try to reconstruct
            var sign = obj["sign"]?.Value<int>() ?? 1;
            if (sign == 0)
                return BigInteger.Zero;
            
            // Default to 1 TRX in SUN for non-zero legacy values
            return new BigInteger(1000000);
        }

        return BigInteger.Zero;
    }

    public override void WriteJson(JsonWriter writer, BigInteger value, JsonSerializer serializer)
    {
        writer.WriteValue(value.ToString());
    }
}
