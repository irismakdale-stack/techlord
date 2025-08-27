using System.Runtime.InteropServices;
using System.Security;

namespace TronColdWallet.Crypto;

/// <summary>
/// Provides secure memory handling for sensitive data like private keys.
/// Ensures sensitive data is properly cleared from memory after use.
/// </summary>
public static class SecureMemory
{
    /// <summary>
    /// Securely clears a byte array by overwriting it with random data and then zeros.
    /// </summary>
    /// <param name="data">The byte array to clear</param>
    public static void Clear(byte[] data)
    {
        if (data == null) return;

        // First pass: overwrite with random data
        var random = SecureRandom.GenerateBytes(data.Length);
        Array.Copy(random, data, data.Length);

        // Second pass: overwrite with zeros
        Array.Clear(data, 0, data.Length);

        // Clear the random data as well
        Array.Clear(random, 0, random.Length);
    }

    /// <summary>
    /// Securely clears a span of bytes.
    /// </summary>
    /// <param name="data">The span to clear</param>
    public static void Clear(Span<byte> data)
    {
        if (data.IsEmpty) return;

        // First pass: overwrite with random data
        var random = SecureRandom.GenerateBytes(data.Length);
        random.CopyTo(data);

        // Second pass: overwrite with zeros
        data.Clear();

        // Clear the random data
        Array.Clear(random, 0, random.Length);
    }

    /// <summary>
    /// Creates a secure copy of a byte array that will be automatically cleared when disposed.
    /// </summary>
    /// <param name="source">Source data to copy</param>
    /// <returns>SecureByteArray containing the copied data</returns>
    public static SecureByteArray CreateSecureCopy(byte[] source)
    {
        return new SecureByteArray(source);
    }

    /// <summary>
    /// Compares two byte arrays in constant time to prevent timing attacks.
    /// </summary>
    /// <param name="a">First array</param>
    /// <param name="b">Second array</param>
    /// <returns>True if arrays are equal, false otherwise</returns>
    public static bool ConstantTimeEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null) return a == b;
        if (a.Length != b.Length) return false;

        int result = 0;
        for (int i = 0; i < a.Length; i++)
        {
            result |= a[i] ^ b[i];
        }

        return result == 0;
    }
}

/// <summary>
/// Represents a secure byte array that automatically clears its contents when disposed.
/// </summary>
public sealed class SecureByteArray : IDisposable
{
    private byte[]? _data;
    private bool _disposed;

    /// <summary>
    /// Initializes a new SecureByteArray with the specified size.
    /// </summary>
    /// <param name="size">Size of the array</param>
    public SecureByteArray(int size)
    {
        if (size < 0) throw new ArgumentException("Size cannot be negative", nameof(size));
        _data = new byte[size];
    }

    /// <summary>
    /// Initializes a new SecureByteArray with a copy of the provided data.
    /// </summary>
    /// <param name="source">Source data to copy</param>
    public SecureByteArray(byte[] source)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        _data = new byte[source.Length];
        Array.Copy(source, _data, source.Length);
    }

    /// <summary>
    /// Gets the length of the secure array.
    /// </summary>
    public int Length
    {
        get
        {
            ThrowIfDisposed();
            return _data?.Length ?? 0;
        }
    }

    /// <summary>
    /// Gets or sets a byte at the specified index.
    /// </summary>
    /// <param name="index">Index of the byte</param>
    /// <returns>Byte value at the index</returns>
    public byte this[int index]
    {
        get
        {
            ThrowIfDisposed();
            return _data![index];
        }
        set
        {
            ThrowIfDisposed();
            _data![index] = value;
        }
    }

    /// <summary>
    /// Copies the secure data to a new byte array.
    /// WARNING: The returned array is not automatically secured and should be cleared manually.
    /// </summary>
    /// <returns>Copy of the data</returns>
    public byte[] ToArray()
    {
        ThrowIfDisposed();
        var result = new byte[_data!.Length];
        Array.Copy(_data, result, _data.Length);
        return result;
    }

    /// <summary>
    /// Copies data from the secure array to the specified destination.
    /// </summary>
    /// <param name="destination">Destination array</param>
    /// <param name="destinationIndex">Starting index in destination</param>
    public void CopyTo(byte[] destination, int destinationIndex = 0)
    {
        ThrowIfDisposed();
        Array.Copy(_data!, 0, destination, destinationIndex, _data!.Length);
    }

    /// <summary>
    /// Copies data to the secure array from the specified source.
    /// </summary>
    /// <param name="source">Source array</param>
    /// <param name="sourceIndex">Starting index in source</param>
    /// <param name="count">Number of bytes to copy</param>
    public void CopyFrom(byte[] source, int sourceIndex = 0, int? count = null)
    {
        ThrowIfDisposed();
        var copyCount = count ?? Math.Min(source.Length - sourceIndex, _data!.Length);
        Array.Copy(source, sourceIndex, _data!, 0, copyCount);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(SecureByteArray));
    }

    /// <summary>
    /// Disposes the secure array and clears its contents.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed && _data != null)
        {
            SecureMemory.Clear(_data);
            _data = null;
            _disposed = true;
        }
    }
}
