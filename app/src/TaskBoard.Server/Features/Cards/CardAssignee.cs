using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Boards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>A Member named on a Card.</summary>
public class CardAssignee
{
    public required Guid CardId { get; init; }

    /// <summary>The Board of the Card, so that the database can require a membership of it.</summary>
    public required Guid BoardId { get; init; }

    public required Guid UserId { get; init; }
}

public class CardAssigneeConfiguration : IEntityTypeConfiguration<CardAssignee>
{
    public void Configure(EntityTypeBuilder<CardAssignee> assignee)
    {
        assignee.HasKey(a => new { a.CardId, a.UserId });
        assignee.HasOne<Card>().WithMany().HasForeignKey(a => a.CardId);
        // Restrict: ending a membership has to unassign first, and mark those Cards as changed.
        assignee.HasOne<BoardMember>().WithMany()
            .HasForeignKey(a => new { a.BoardId, a.UserId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
