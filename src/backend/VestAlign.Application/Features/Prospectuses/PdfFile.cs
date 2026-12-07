namespace VestAlign.Application.Features.Prospectuses;

/// <summary>Size-capped reading and the PDF signature check, shared by the upload and the fetcher.</summary>
public static class PdfFile
{
    private static ReadOnlySpan<byte> Signature => "%PDF-"u8;

    /// <summary>True when the content starts with <c>%PDF-</c>.</summary>
    public static bool HasSignature(ReadOnlySpan<byte> content) => content.StartsWith(Signature);

    /// <summary>The whole stream, or null as soon as it is longer than <paramref name="maxBytes"/> (the rest is not read).</summary>
    public static async Task<byte[]?> ReadCappedAsync(Stream stream, int maxBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
