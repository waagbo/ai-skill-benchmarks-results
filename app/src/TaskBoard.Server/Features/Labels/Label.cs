using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Labels;
using TaskBoard.Rules.Labels;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Labels
{
    public sealed class Label
    {
        public Guid Id { get; set; }

        public Guid BoardId { get; set; }

        public required string Name { get; set; }

        public LabelColour Colour { get; set; }
    }

    /// <summary>A Label that is on a Card.</summary>
    public sealed class CardLabel
    {
        public Guid CardId { get; set; }

        public Guid LabelId { get; set; }

        /// <summary>A Card shows its Labels in the order they were put on.</summary>
        public int Position { get; set; }
    }

    public sealed class LabelConfiguration : IEntityTypeConfiguration<Label>
    {
        public void Configure(EntityTypeBuilder<Label> builder)
        {
            builder.Property(label => label.Name).HasMaxLength(LabelSummary.MaxNameLength);
            builder.HasOne<Board>().WithMany().HasForeignKey(label => label.BoardId);
            builder.HasIndex(label => new { label.BoardId, label.Name }).IsUnique();
        }
    }

    public sealed class CardLabelConfiguration : IEntityTypeConfiguration<CardLabel>
    {
        public void Configure(EntityTypeBuilder<CardLabel> builder)
        {
            builder.HasKey(cardLabel => new { cardLabel.CardId, cardLabel.LabelId });
            builder.HasOne<Card>().WithMany().HasForeignKey(cardLabel => cardLabel.CardId);
            builder.HasOne<Label>().WithMany().HasForeignKey(cardLabel => cardLabel.LabelId);
        }
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Labels.Label> Labels => Set<Features.Labels.Label>();

        public DbSet<Features.Labels.CardLabel> CardLabels => Set<Features.Labels.CardLabel>();
    }
}
