using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

/// <summary>A signed-in session. The cookie holds only the random key; this row holds only its hash.</summary>
public sealed class AuthSession
{
    public required string KeyHash { get; set; }
    public required byte[] Ticket { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();

    public DbSet<Board> Boards => Set<Board>();

    public DbSet<CardList> Lists => Set<CardList>();
    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(user => user.DisplayName).HasMaxLength(100);
        builder.Entity<AuthSession>().HasKey(session => session.KeyHash);

        builder.Entity<Board>().Property(board => board.Name).HasMaxLength(TextRules.BoardName);
        builder.Entity<Membership>().HasKey(member => new { member.BoardId, member.UserId });
        builder.Entity<Membership>()
            .HasIndex(member => member.BoardId, "IX_Memberships_OneOwner")
            .IsUnique()
            .HasFilter($"\"Role\" = {(int)BoardRole.Owner}");
        builder.Entity<Label>().Property(label => label.Name).HasMaxLength(TextRules.LabelName);
        builder.Entity<Label>().Property(label => label.NormalizedName).HasMaxLength(TextRules.LabelName);
        builder.Entity<Label>().HasIndex(label => new { label.BoardId, label.NormalizedName }).IsUnique();

        builder.Entity<CardList>().Property(list => list.Name).HasMaxLength(TextRules.ListName);
        builder.Entity<Card>().Property(card => card.Title).HasMaxLength(TextRules.CardTitle);
        builder.Entity<Card>().Property(card => card.Description).HasMaxLength(TextRules.Description);
        builder.Entity<Card>().Property(card => card.Version).IsConcurrencyToken();
        builder.Entity<ChecklistItem>().Property(item => item.Text).HasMaxLength(TextRules.ChecklistItem);
        // Ids are given by the application, so that a new item on a known card is inserted, not updated.
        builder.Entity<ChecklistItem>().Property(item => item.Id).ValueGeneratedNever();
        builder.Entity<CardLabel>().HasKey(link => new { link.CardId, link.LabelId });
        builder.Entity<Assignment>().HasKey(link => new { link.CardId, link.UserId });
        builder.Entity<Assignment>().HasOne<AppUser>().WithMany().HasForeignKey(link => link.UserId);
    }
}
