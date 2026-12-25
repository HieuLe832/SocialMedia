namespace SocialMedia.Domain.Content;

public static class ImageFormat
{
    public static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (header.Length < 12)
            return null;
        if (header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return "image/png";
        if (header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff)
            return "image/jpeg";
        if (header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }
}
