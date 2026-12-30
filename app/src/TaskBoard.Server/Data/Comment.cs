using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

/// <summary>Something a User has written on a Card. It cannot be edited.</summary>
public sealed class Comment
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    /// <summary>A User rather than a Membership, so that the Comment outlives the author's removal.</summary>
    public Guid AuthorId { get; set; }

    public AppUser Author { get; set; } = null!;

    public required string Text { get; set; }

    public DateTimeOffset WrittenAt { get; set; }

    /// <summary>Set for a Deleted comment. It stays stored (ADR-0001), but nobody sees it.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> comment)
    {
        comment.Property(c => c.Text).HasMaxLength(AddCommentRequest.TextMaxLength);
        comment.HasOne<Card>().WithMany(c => c.Comments).HasForeignKey(c => c.CardId);
        comment.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Comment> Comments => Set<Comment>();

    /// <summary>The Card's Comments, oldest first, so not the Deleted ones.</summary>
    public IQueryable<Comment> CommentsOf(Guid cardId) =>
        Comments.Where(c => c.CardId == cardId && c.DeletedAt == null)
            .OrderBy(c => c.WrittenAt).ThenBy(c => c.Id);
}
