using System.Buffers.Binary;

namespace VestAlign.Application.Features.Embeddings;

/// <summary>The seed's vector format: float32 little-endian, base64 per vector (ADR-0009). Same bytes on every machine.</summary>
public static class VectorEncoding
{
    public static string Encode(ReadOnlySpan<float> vector)
    {
        var bytes = new byte[vector.Length * sizeof(float)];
        for (var i = 0; i < vector.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * sizeof(float)), vector[i]);
        }

        return Convert.ToBase64String(bytes);
    }

    /// <summary>The vector, or null when the text is not base64, has the wrong length or holds a non-finite value.</summary>
    public static float[]? TryDecode(string? base64, int dimension)
    {
        if (base64 is null || base64.Length != (dimension * sizeof(float) + 2) / 3 * 4)
        {
            return null;
        }

        var bytes = new byte[dimension * sizeof(float)];
        if (!Convert.TryFromBase64String(base64, bytes, out var written) || written != bytes.Length)
        {
            return null;
        }

        var vector = new float[dimension];
        for (var i = 0; i < dimension; i++)
        {
            vector[i] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(i * sizeof(float)));
            if (!float.IsFinite(vector[i]))
            {
                return null;
            }
        }

        return vector;
    }
}
