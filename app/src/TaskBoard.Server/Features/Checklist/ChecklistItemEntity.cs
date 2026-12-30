using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Checklist
{
    public sealed class ChecklistItemEntity
    {
        public Guid Id { get; set; }

        public Guid CardId { get; set; }

        public required string Text { get; set; }

        public bool Done { get; set; }

        /// <summary>The place in the Checklist, ascending from the top.</summary>
        public int Position { get; set; }
    }

    public sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItemEntity>
    {
        public void Configure(EntityTypeBuilder<ChecklistItemEntity> builder)
        {
            builder.ToTable("ChecklistItems");
            builder.Property(item => item.Text).HasMaxLength(ChecklistItem.MaxTextLength);
            builder.HasOne<Card>().WithMany().HasForeignKey(item => item.CardId);
        }
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Checklist.ChecklistItemEntity> ChecklistItems => Set<Features.Checklist.ChecklistItemEntity>();
    }
}
