using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Assignees
{
    /// <summary>A Member assigned to a Card.</summary>
    public sealed class CardAssignee
    {
        public Guid CardId { get; set; }

        public Guid UserId { get; set; }
    }

    public sealed class CardAssigneeConfiguration : IEntityTypeConfiguration<CardAssignee>
    {
        public void Configure(EntityTypeBuilder<CardAssignee> builder)
        {
            builder.HasKey(assignee => new { assignee.CardId, assignee.UserId });
            builder.HasOne<Card>().WithMany().HasForeignKey(assignee => assignee.CardId);
            builder.HasOne<AppUser>().WithMany().HasForeignKey(assignee => assignee.UserId);
        }
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Assignees.CardAssignee> CardAssignees => Set<Features.Assignees.CardAssignee>();
    }
}
