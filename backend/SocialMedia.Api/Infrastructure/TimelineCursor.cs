using System.Buffers.Binary;
using Microsoft.AspNetCore.WebUtilities;
namespace SocialMedia.Api.Infrastructure;

internal readonly record struct TimelineCursor(DateTimeOffset CreatedAt, Guid Id)
{
    public static TimelineCursor? Decode(string? value)
    {
        if (value is null)
            return null;

        if (value.Length != 32)
            throw new ApiException(400, "Invalid cursor.");

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(value);
            var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(0, 8));
            return new TimelineCursor(new DateTimeOffset(ticks, TimeSpan.Zero), new Guid(bytes.AsSpan(8, 16)));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            throw new ApiException(400, "Invalid cursor.");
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
