using SocialMedia.Infrastructure.Identity;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Domain.SocialGraph;
using SocialMedia.Application;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Tests.Unit;

public sealed class InfrastructureTests
{
    [Fact]
    public void Refresh_tokens_are_random_and_hash_to_known_sha256_value()
    {
        var tokens = Enumerable.Range(0, 32).Select(_ => TokenService.GenerateRefreshToken()).ToArray();
        Assert.All(tokens, token => Assert.Matches("^[0-9A-F]{64}$", token));
        Assert.Equal(tokens.Length, tokens.Distinct().Count());
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", TokenService.HashRefreshToken("abc"));
    }

    [Fact]
    public void Pair_lock_order_is_consistent_with_postgres_uuid_order()
    {
        var lower = Guid.Parse("00000001-0000-0000-0000-000000000000");
        var upper = Guid.Parse("10000000-0000-0000-0000-000000000000");
        Assert.Equal((lower, upper), SocialPair.Order(lower, upper));
        Assert.Equal((lower, upper), SocialPair.Order(upper, lower));
        Assert.Equal((lower, lower), SocialPair.Order(lower, lower));
    }

    [Theory]
    [InlineData("DuplicateUserName", 409)]
    [InlineData("DuplicateEmail", 409)]
    [InlineData("ConcurrencyFailure", 409)]
    [InlineData("PasswordTooShort", 400)]
    public void Identity_errors_map_to_http_status(string code, int status)
    {
        var result = IdentityResult.Failed(new IdentityError { Code = code, Description = "test error" });
        var exception = Assert.Throws<UseCaseException>(() => IdentityErrors.EnsureSuccess(result));
        Assert.Equal(status == 409 ? ErrorKind.Conflict : ErrorKind.Validation, exception.Kind);
        Assert.Equal("test error", exception.Message);
    }

    [Fact]
    public void Valid_identity_result_and_principal_claims_are_returned()
    {
        IdentityErrors.EnsureSuccess(IdentityResult.Success);
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString()), new Claim("sid", sessionId.ToString())]));
        Assert.Equal(userId, principal.UserId());
        Assert.Equal(sessionId, principal.SessionId());
    }

    [Theory]
    [InlineData("0001-01-01T00:00:00+00:00")]
    [InlineData("2026-12-23T12:01:02.1234567+07:00")]
    [InlineData("9999-12-31T23:59:59.9999999+00:00")]
    public void Timeline_cursor_roundtrips_id_and_utc_ticks(string timestamp)
    {
        var point = new TimelinePosition(DateTimeOffset.Parse(timestamp), Guid.NewGuid());
        var encoded = TimelineCursor.Encode(point);
        Assert.Matches("^[A-Za-z0-9_-]{32}$", encoded);
        var decoded = TimelineCursor.Decode(encoded)!.Value;
        Assert.Equal(point.Id, decoded.Id);
        Assert.Equal(point.CreatedAt.UtcTicks, decoded.CreatedAt.UtcTicks);
        Assert.Equal(TimeSpan.Zero, decoded.CreatedAt.Offset);
        Assert.Null(TimelineCursor.Decode(null));
    }

    [Fact]
    public void Timeline_cursor_preserves_the_original_wire_format()
    {
        const string original = "AAAAAAAAAAAzIhEAVUR3ZoiZqrvM3e7_";
        var id = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");
        Assert.Equal(original, TimelineCursor.Encode(new TimelinePosition(DateTimeOffset.MinValue, id)));
        Assert.Equal(id, TimelineCursor.Decode(original)!.Value.Id);
        Assert.Equal(DateTimeOffset.MinValue, TimelineCursor.Decode(original)!.Value.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    [InlineData("________________________________")]
    public void Timeline_cursor_rejects_invalid_values(string encoded)
    {
        Assert.Equal(ErrorKind.Validation, Assert.Throws<UseCaseException>(() => TimelineCursor.Decode(encoded)).Kind);
    }
}
