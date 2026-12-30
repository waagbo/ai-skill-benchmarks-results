using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(Limits.Name);
        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.Name);
        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.Name);
            label.Property(l => l.Color).HasMaxLength(20);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        });
        builder.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.Name);
        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.Property(c => c.Version).IsConcurrencyToken();
        });
        builder.Entity<CardLabel>(link =>
        {
            link.HasKey(l => new { l.CardId, l.LabelId });
            link.HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId);
        });
        builder.Entity<CardAssignee>(link =>
        {
            link.HasKey(a => new { a.CardId, a.UserId });
            link.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });
        builder.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
    }
}
