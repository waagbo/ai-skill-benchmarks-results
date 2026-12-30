using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.Name).HasMaxLength(100);

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });

        builder.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.ListName);

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.Property(c => c.Version).IsConcurrencyToken();
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        });

        builder.Entity<CardLabel>().HasKey(l => new { l.CardId, l.LabelId });
        builder.Entity<CardAssignee>().HasKey(a => new { a.CardId, a.UserId });
        builder.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
    }
}
