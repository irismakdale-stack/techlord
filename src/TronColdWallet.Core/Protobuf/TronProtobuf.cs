using System;
using System.Collections.Generic;
using System.IO;

namespace TronColdWallet.Core.Protobuf;

/// <summary>
/// TRON transaction contract types as defined in TRON protocol
/// </summary>
public enum ContractType
{
    AccountCreateContract = 0,
    TransferContract = 1,
    TransferAssetContract = 2,
    VoteAssetContract = 3,
    VoteWitnessContract = 4,
    WitnessCreateContract = 5,
    AssetIssueContract = 6,
    WitnessUpdateContract = 8,
    ParticipateAssetIssueContract = 9,
    AccountUpdateContract = 10,
    FreezeBalanceContract = 11,
    UnfreezeBalanceContract = 12,
    WithdrawBalanceContract = 13,
    UnfreezeAssetContract = 14,
    UpdateAssetContract = 15,
    ProposalCreateContract = 16,
    ProposalApproveContract = 17,
    ProposalDeleteContract = 18,
    SetAccountIdContract = 19,
    CustomContract = 20,
    CreateSmartContract = 30,
    TriggerSmartContract = 31,
    GetContract = 32,
    UpdateSettingContract = 33,
    ExchangeCreateContract = 41,
    ExchangeInjectContract = 42,
    ExchangeWithdrawContract = 43,
    ExchangeTransactionContract = 44,
    UpdateEnergyLimitContract = 45,
    AccountPermissionUpdateContract = 46,
    ClearABIContract = 48,
    UpdateBrokerageContract = 49,
    ShieldedTransferContract = 51,
    MarketSellAssetContract = 52,
    MarketCancelOrderContract = 53,
    FreezeBalanceV2Contract = 54,
    UnfreezeBalanceV2Contract = 55,
    WithdrawExpireUnfreezeContract = 56,
    DelegateResourceContract = 57,
    UnDelegateResourceContract = 58,
    CancelAllUnfreezeV2Contract = 59
}

/// <summary>
/// Protobuf wire format types
/// </summary>
public enum WireType
{
    Varint = 0,
    Fixed64 = 1,
    LengthDelimited = 2,
    StartGroup = 3,
    EndGroup = 4,
    Fixed32 = 5
}




/// <summary>
/// Protobuf encoding utilities for TRON transactions
/// </summary>
public static class ProtobufEncoder
{
    /// <summary>
    /// Encodes a varint (variable-length integer) according to protobuf specification
    /// </summary>
    public static byte[] EncodeVarint(ulong value)
    {
        var result = new List<byte>();

        while (value >= 0x80)
        {
            result.Add((byte)(value | 0x80));
            value >>= 7;
        }
        result.Add((byte)value);

        return result.ToArray();
    }

    /// <summary>
    /// Encodes a signed varint using ZigZag encoding
    /// </summary>
    public static byte[] EncodeSignedVarint(long value)
    {
        var zigzag = (ulong)((value << 1) ^ (value >> 63));
        return EncodeVarint(zigzag);
    }

    /// <summary>
    /// Encodes a field tag (field number + wire type)
    /// </summary>
    public static byte[] EncodeTag(int fieldNumber, WireType wireType)
    {
        var tag = (uint)((fieldNumber << 3) | (int)wireType);
        return EncodeVarint(tag);
    }

    /// <summary>
    /// Encodes a length-delimited field (bytes, string, embedded message)
    /// </summary>
    public static byte[] EncodeLengthDelimited(int fieldNumber, byte[] data)
    {
        var result = new List<byte>();

        // Add field tag
        result.AddRange(EncodeTag(fieldNumber, WireType.LengthDelimited));

        // Add length
        result.AddRange(EncodeVarint((ulong)data.Length));

        // Add data
        result.AddRange(data);

        return result.ToArray();
    }

    /// <summary>
    /// Encodes a varint field
    /// </summary>
    public static byte[] EncodeVarintField(int fieldNumber, ulong value)
    {
        var result = new List<byte>();

        // Add field tag
        result.AddRange(EncodeTag(fieldNumber, WireType.Varint));

        // Add value
        result.AddRange(EncodeVarint(value));

        return result.ToArray();
    }

    /// <summary>
    /// Encodes a signed varint field
    /// </summary>
    public static byte[] EncodeSignedVarintField(int fieldNumber, long value)
    {
        var result = new List<byte>();

        // Add field tag
        result.AddRange(EncodeTag(fieldNumber, WireType.Varint));

        // Add value
        result.AddRange(EncodeSignedVarint(value));

        return result.ToArray();
    }
}
