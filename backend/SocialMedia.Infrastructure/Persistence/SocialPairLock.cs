using System.Buffers.Binary;
using SocialMedia.Domain.SocialGraph;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;

namespace SocialMedia.Infrastructure.Persistence;

internal sealed class SocialPairLock(AppDbContext db)
{
    // Call inside a database transaction. All operations on the same pair serialize.
    public Task AcquireAsync(Guid left, Guid right, CancellationToken cancellationToken)
    {
        var (first, second) = SocialPair.Order(left, right);
        var bytes = new byte[32];
        first.TryWriteBytes(bytes.AsSpan(0, 16));
        second.TryWriteBytes(bytes.AsSpan(16, 16));
        var key = BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(bytes));
        return db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
    }
}
