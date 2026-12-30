using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Features.Lists;

namespace TaskBoard.Server.Features.Cards
{
    /// <summary>A feature adds its columns in a part of this class in its own folder.</summary>
    public sealed partial class Card
    {
        public Guid Id { get; set; }

        public Guid ListId { get; set; }

        public BoardList List { get; set; } = null!;

        public required string Title { get; set; }

        public string Description { get; set; } = "";

        /// <summary>The place in the List, ascending from the top. Meaningless on an Archived card.</summary>
        public int Position { get; set; }

        /// <summary>See <see cref="Rules.Cards.CardVersion"/>.</summary>
        public int Version { get; set; }

        public bool Archived { get; set; }
    }

    public sealed class CardConfiguration : IEntityTypeConfiguration<Card>
    {
        public void Configure(EntityTypeBuilder<Card> builder)
        {
            builder.Property(card => card.Title).HasMaxLength(CardFields.MaxTitleLength);
            builder.Property(card => card.Description).HasMaxLength(CardFields.MaxDescriptionLength);
        }
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Cards.Card> Cards => Set<Features.Cards.Card>();
    }
}
