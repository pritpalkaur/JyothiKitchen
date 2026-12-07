namespace FoodOrdering.Application.Common.Images;

/// <summary>
/// Detects an image type from its first bytes. The file name and Content-Type header sent by the
/// browser are not trusted: only JPEG, PNG and WebP content is accepted.
/// </summary>
public static class ImageFormat
{
    public const long MaxBytes = 2 * 1024 * 1024;

    /// <returns>The file extension (".jpg", ".png", ".webp"), or null if the content is not a supported image.</returns>
    public static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";

        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";

        if (header.Length >= 12
            && header[..4].SequenceEqual("RIFF"u8)
            && header[8..12].SequenceEqual("WEBP"u8))
            return ".webp";

        return null;
    }
}
