using System.Buffers.Binary;
using SocialMedia.Application;
using Microsoft.AspNetCore.WebUtilities;
namespace SocialMedia.Infrastructure.Persistence;

internal static class TimelineCursor
{
    public static TimelinePosition? Decode(string? value)
    {
        if (value is null)
            return null;

        if (value.Length != 32)
            throw new UseCaseException(ErrorKind.Validation, "Invalid cursor.");

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(value);
            var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(0, 8));
            return new TimelinePosition(new DateTimeOffset(ticks, TimeSpan.Zero), new Guid(bytes.AsSpan(8, 16)));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            throw new UseCaseException(ErrorKind.Validation, "Invalid cursor.");
        }
    }

    public static string Encode(TimelinePosition point)
    {
        var bytes = new byte[24];
        BinaryPrimitives.WriteInt64BigEndian(bytes, point.CreatedAt.UtcTicks);
        point.Id.TryWriteBytes(bytes.AsSpan(8));
        return WebEncoders.Base64UrlEncode(bytes);
    }
}
