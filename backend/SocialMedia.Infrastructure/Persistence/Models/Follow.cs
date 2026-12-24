namespace SocialMedia.Api.Domain;

public sealed class Follow
{
    public Guid FollowerId { get; set; }
    public AppUser Follower { get; set; } = null!;
    public Guid FolloweeId { get; set; }
    public AppUser Followee { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
