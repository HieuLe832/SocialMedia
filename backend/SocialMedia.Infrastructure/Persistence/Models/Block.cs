namespace SocialMedia.Api.Domain;

public sealed class Block
{
    public Guid BlockerId { get; set; }
    public AppUser Blocker { get; set; } = null!;
    public Guid BlockedId { get; set; }
    public AppUser Blocked { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
