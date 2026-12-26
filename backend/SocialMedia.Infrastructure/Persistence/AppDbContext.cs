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
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ConversationReadState> ConversationReadStates => Set<ConversationReadState>();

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
            entity.Property(post => post.ImageContentType).HasMaxLength(16);
            entity.HasIndex(post => new { post.AuthorId, post.CreatedAt, post.Id }).IsDescending(false, true, true);
            entity.HasIndex(post => new { post.CreatedAt, post.Id }).IsDescending();
            entity.HasIndex(post => post.AuthorId).IsUnique().HasFilter("\"IsPinned\" = TRUE");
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
            entity.Property(notification => notification.PendingDelivery).HasDefaultValue(false);
            entity.HasIndex(notification => new { notification.CreatedAt, notification.Id })
                .HasFilter("\"PendingDelivery\"");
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

        builder.Entity<Report>(entity =>
        {
            entity.ToTable("Reports");
            entity.HasKey(report => report.Id);
            entity.Property(report => report.TargetType).HasConversion<string>().HasMaxLength(10);
            entity.Property(report => report.Status).HasConversion<string>().HasMaxLength(10);
            entity.Property(report => report.TargetPreview).HasMaxLength(Post.MaxContentLength);
            entity.Property(report => report.Reason).HasMaxLength(500);
            entity.Property(report => report.ResolutionNotes).HasMaxLength(500);
            entity.Property(report => report.Decision).HasMaxLength(20);
            entity.HasIndex(report => new { report.ReporterId, report.TargetType, report.TargetId }).IsUnique().HasFilter("\"Status\" = 'Pending'");
            entity.HasIndex(report => new { report.Status, report.CreatedAt, report.Id }).IsDescending(false, true, true);
            entity.HasOne(report => report.Reporter).WithMany().HasForeignKey(report => report.ReporterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(report => report.ResolvedBy).WithMany().HasForeignKey(report => report.ResolvedById).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Conversation>(entity =>
        {
            entity.ToTable("Conversations", table => table.HasCheckConstraint("CK_Conversations_OrderedParticipants", "\"FirstUserId\" < \"SecondUserId\""));
            entity.HasKey(conversation => conversation.Id);
            entity.HasIndex(conversation => new { conversation.FirstUserId, conversation.SecondUserId }).IsUnique();
            entity.HasIndex(conversation => new { conversation.FirstUserId, conversation.LastActivityAt, conversation.Id }).IsDescending(false, true, true);
            entity.HasIndex(conversation => new { conversation.SecondUserId, conversation.LastActivityAt, conversation.Id }).IsDescending(false, true, true);
            entity.HasOne(conversation => conversation.FirstUser).WithMany().HasForeignKey(conversation => conversation.FirstUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(conversation => conversation.SecondUser).WithMany().HasForeignKey(conversation => conversation.SecondUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Message>(entity =>
        {
            entity.ToTable("Messages", table => table.HasCheckConstraint("CK_Messages_ContentNotBlank", "length(btrim(\"Content\")) > 0"));
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Sequence).UseIdentityAlwaysColumn();
            entity.Property(message => message.Content).HasMaxLength(Message.MaxContentLength).IsRequired();
            entity.HasIndex(message => new { message.ConversationId, message.Sequence }).IsUnique().IsDescending(false, true);
            entity.HasOne(message => message.Conversation).WithMany(conversation => conversation.Messages)
                .HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(message => message.Sender).WithMany().HasForeignKey(message => message.SenderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConversationReadState>(entity =>
        {
            entity.ToTable("ConversationReadStates", table => table.HasCheckConstraint("CK_ConversationReadStates_Nonnegative", "\"LastReadSequence\" >= 0"));
            entity.HasKey(state => new { state.ConversationId, state.UserId });
            entity.HasOne(state => state.Conversation).WithMany(conversation => conversation.ReadStates)
                .HasForeignKey(state => state.ConversationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(state => state.User).WithMany().HasForeignKey(state => state.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
