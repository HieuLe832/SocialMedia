using System.Buffers.Binary;
using Microsoft.AspNetCore.WebUtilities;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Posts;

internal readonly record struct PostCursor(DateTimeOffset CreatedAt, Guid Id)
{
    public static PostCursor? Decode(string? value)
    {
        if (value is null)
            return null;

        if (value.Length != 32)
            throw new ApiException(400, "Invalid post cursor.");

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(value);
            var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(0, 8));
            return new PostCursor(new DateTimeOffset(ticks, TimeSpan.Zero), new Guid(bytes.AsSpan(8, 16)));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            throw new ApiException(400, "Invalid post cursor.");
        }
    }

    public string Encode()
    {
        var bytes = new byte[24];
        BinaryPrimitives.WriteInt64BigEndian(bytes, CreatedAt.UtcTicks);
        Id.TryWriteBytes(bytes.AsSpan(8));
        return WebEncoders.Base64UrlEncode(bytes);
    }
}
