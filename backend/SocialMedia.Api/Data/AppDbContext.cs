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
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<Block> Blocks => Set<Block>();
    public DbSet<Notification> Notifications => Set<Notification>();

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

        builder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comments", table =>
            {
                table.HasCheckConstraint("CK_Comments_Content", "(\"DeletedAt\" IS NULL AND length(btrim(\"Content\")) > 0) OR (\"DeletedAt\" IS NOT NULL AND \"Content\" = '')");
                table.HasCheckConstraint("CK_Comments_DistinctParent", "\"ParentCommentId\" <> \"Id\"");
            });
            entity.HasKey(comment => comment.Id);
            entity.HasAlternateKey(comment => new { comment.Id, comment.PostId });
            entity.Property(comment => comment.Content).HasMaxLength(Comment.MaxContentLength).IsRequired();
            entity.HasIndex(comment => new { comment.PostId, comment.ParentCommentId, comment.CreatedAt, comment.Id }).IsDescending(false, false, true, true);
            entity.HasOne(comment => comment.Post).WithMany(post => post.Comments)
                .HasForeignKey(comment => comment.PostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(comment => comment.Author).WithMany()
                .HasForeignKey(comment => comment.AuthorId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(comment => comment.Parent).WithMany(comment => comment.Replies)
                .HasForeignKey(comment => new { comment.ParentCommentId, comment.PostId })
                .HasPrincipalKey(comment => new { comment.Id, comment.PostId }).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Bookmark>(entity =>
        {
            entity.ToTable("Bookmarks");
            entity.HasKey(bookmark => new { bookmark.PostId, bookmark.UserId });
            entity.HasIndex(bookmark => new { bookmark.UserId, bookmark.CreatedAt, bookmark.PostId }).IsDescending(false, true, true);
            entity.HasOne(bookmark => bookmark.Post).WithMany(post => post.Bookmarks)
                .HasForeignKey(bookmark => bookmark.PostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(bookmark => bookmark.User).WithMany()
                .HasForeignKey(bookmark => bookmark.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Block>(entity =>
        {
            entity.ToTable("Blocks", table => table.HasCheckConstraint("CK_Blocks_DistinctUsers", "\"BlockerId\" <> \"BlockedId\""));
            entity.HasKey(block => new { block.BlockerId, block.BlockedId });
            entity.HasOne(block => block.Blocker).WithMany()
                .HasForeignKey(block => block.BlockerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(block => block.Blocked).WithMany()
                .HasForeignKey(block => block.BlockedId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications", table => table.HasCheckConstraint("CK_Notifications_DistinctUsers", "\"RecipientId\" <> \"ActorId\""));
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Type).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(notification => new { notification.RecipientId, notification.CreatedAt, notification.Id }).IsDescending(false, true, true);
            entity.HasOne(notification => notification.Recipient).WithMany()
                .HasForeignKey(notification => notification.RecipientId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(notification => notification.Actor).WithMany()
                .HasForeignKey(notification => notification.ActorId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(notification => notification.Post).WithMany()
                .HasForeignKey(notification => notification.PostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(notification => notification.Comment).WithMany()
                .HasForeignKey(notification => notification.CommentId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
