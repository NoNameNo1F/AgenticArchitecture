namespace AgentIntelligent.Application.Chat;

/// <summary>
/// Validates uploaded files against allowed MIME types, size limits, and magic-byte signatures.
/// </summary>
public static class FileValidator
{
    public static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp",
        "text/plain",
        "text/csv",
        "application/json",
        "application/pdf"
    };

    public const long MaxFileSizeBytes = 20L * 1024 * 1024; // 20 MB
    public const int  MaxFileCount     = 5;

    // Magic byte signatures for binary formats.
    private static readonly byte[] MagicPng  = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] MagicJpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] MagicRiff = [0x52, 0x49, 0x46, 0x46]; // RIFF header (WEBP)
    private static readonly byte[] MagicWebP = [0x57, 0x45, 0x42, 0x50]; // "WEBP" at offset 8
    private static readonly byte[] MagicPdf  = [0x25, 0x50, 0x44, 0x46]; // %PDF
    private static readonly byte[] MagicZip  = [0x50, 0x4B, 0x03, 0x04]; // PK.. (zip/docx/jar)
    private static readonly byte[] MagicZipE = [0x50, 0x4B, 0x05, 0x06]; // PK empty zip

    /// <summary>
    /// Validates MIME type against the allow-list.
    /// Returns null on success; an error message on failure.
    /// </summary>
    public static string? ValidateMimeType(string mimeType)
    {
        if (!AllowedMimeTypes.Contains(mimeType))
            return $"Unsupported file type '{mimeType}'. Allowed types: {string.Join(", ", AllowedMimeTypes)}.";
        return null;
    }

    /// <summary>
    /// Reads the first 16 bytes of the stream and verifies the magic signature matches the
    /// declared MIME type. ZIP-family archives are always rejected regardless of declared MIME.
    /// Text-based formats (csv, plain, json) have no fixed magic and are accepted as-is.
    /// The stream position is reset to its original position after sniffing.
    /// Returns null on success; an error message on mismatch or spoofing attempt.
    /// </summary>
    public static async Task<string?> SniffMimeAsync(
        Stream stream, string declaredMimeType, CancellationToken ct = default)
    {
        var header           = new byte[16];
        var originalPosition = stream.CanSeek ? stream.Position : 0L;
        var bytesRead        = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

        if (stream.CanSeek)
            stream.Position = originalPosition;

        // ZIP-family archives are always blocked, regardless of declared MIME.
        if (StartsWith(header, bytesRead, MagicZip) || StartsWith(header, bytesRead, MagicZipE))
            return "File content detected as a ZIP archive; this type is not permitted regardless of extension.";

        return declaredMimeType.ToLowerInvariant() switch
        {
            "image/png"       => StartsWith(header, bytesRead, MagicPng)  ? null : "File content does not match declared type image/png.",
            "image/jpeg"      => StartsWith(header, bytesRead, MagicJpeg) ? null : "File content does not match declared type image/jpeg.",
            "image/webp"      => IsWebP(header, bytesRead)                ? null : "File content does not match declared type image/webp.",
            "application/pdf" => StartsWith(header, bytesRead, MagicPdf)  ? null : "File content does not match declared type application/pdf.",
            // Text-based formats (csv, plain, json) have no fixed binary magic — pass through.
            _ => null
        };
    }

    /// <summary>
    /// Validates file size. Returns null on success; an error message on failure.
    /// </summary>
    public static string? ValidateSize(long sizeBytes)
    {
        if (sizeBytes > MaxFileSizeBytes)
            return $"File exceeds 20 MB limit (received {sizeBytes / (1024 * 1024.0):F1} MB).";
        return null;
    }

    /// <summary>
    /// Validates that file count does not exceed the maximum allowed.
    /// </summary>
    public static string? ValidateCount(int count)
    {
        if (count > MaxFileCount)
            return $"Too many files. Maximum {MaxFileCount} files allowed per message.";
        return null;
    }

    private static bool StartsWith(byte[] header, int bytesRead, byte[] signature) =>
        bytesRead >= signature.Length &&
        header.AsSpan(0, signature.Length).SequenceEqual(signature);

    private static bool IsWebP(byte[] header, int bytesRead) =>
        bytesRead >= 12 &&
        StartsWith(header, bytesRead, MagicRiff) &&
        header.AsSpan(8, 4).SequenceEqual(MagicWebP);
}
