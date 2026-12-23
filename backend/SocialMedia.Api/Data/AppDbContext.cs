using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Domain;

namespace SocialMedia.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AuthSession> Sessions => Set<AuthSession>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();
    public DbSet<Follow> Follows => Set<Follow>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(user => user.DisplayName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.Bio).HasMaxLength(500).IsRequired();
            entity.Property(user => user.AvatarUrl).HasMaxLength(256);
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });

        builder.Entity<AuthSession>(entity =>
        {
            entity.ToTable("Sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.RefreshTokenHash).HasMaxLength(64).IsRequired();
            entity.Property(session => session.SecurityStamp).HasMaxLength(256).IsRequired();
            entity.HasIndex(session => session.RefreshTokenHash).IsUnique();
            entity.HasIndex(session => new { session.UserId, session.RevokedAt });
            entity.HasOne(session => session.User)
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Post>(entity =>
        {
            entity.ToTable("Posts", table => table.HasCheckConstraint("CK_Posts_ContentNotBlank", "length(btrim(\"Content\")) > 0"));
            entity.HasKey(post => post.Id);
            entity.Property(post => post.Content).HasMaxLength(Post.MaxContentLength).IsRequired();
            entity.HasIndex(post => new { post.AuthorId, post.CreatedAt, post.Id }).IsDescending(false, true, true);
            entity.HasIndex(post => new { post.CreatedAt, post.Id }).IsDescending();
            entity.HasOne(post => post.Author)
                .WithMany()
                .HasForeignKey(post => post.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PostLike>(entity =>
        {
            entity.ToTable("PostLikes");
            entity.HasKey(like => new { like.PostId, like.UserId });
            entity.HasOne(like => like.Post)
                .WithMany(post => post.Likes)
                .HasForeignKey(like => like.PostId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(like => like.User)
                .WithMany()
                .HasForeignKey(like => like.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Follow>(entity =>
        {
            entity.ToTable("Follows", table => table.HasCheckConstraint("CK_Follows_DistinctUsers", "\"FollowerId\" <> \"FolloweeId\""));
            entity.HasKey(follow => new { follow.FollowerId, follow.FolloweeId });
            entity.HasOne(follow => follow.Follower).WithMany()
                .HasForeignKey(follow => follow.FollowerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(follow => follow.Followee).WithMany()
                .HasForeignKey(follow => follow.FolloweeId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
