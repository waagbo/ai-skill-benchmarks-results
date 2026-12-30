using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

/// <summary>What a Member has written on a Card. It cannot be edited.</summary>
public sealed class Comment
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    /// <summary>A User and not a Membership, so that the Comment outlives its author's time on the Board.</summary>
    public Guid AuthorId { get; set; }

    public AppUser Author { get; private set; } = null!;

    public required string Text { get; set; }

    public DateTimeOffset WrittenAt { get; set; }

    /// <summary>Set while it is a Deleted comment: kept, but never sent to a browser (ADR-0001).</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> comment)
    {
        comment.Property(c => c.Text).HasMaxLength(AddCommentRequest.TextMaxLength);
        comment.HasOne<Card>().WithMany(c => c.Comments).HasForeignKey(c => c.CardId);
        comment.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Comment> Comments => Set<Comment>();

    /// <summary>The Comments of the Card, so not the Deleted ones, oldest first.</summary>
    public IQueryable<Comment> CommentsOf(Guid cardId) =>
        Comments.Where(c => c.CardId == cardId && c.DeletedAt == null)
            .OrderBy(c => c.WrittenAt).ThenBy(c => c.Id);
}
