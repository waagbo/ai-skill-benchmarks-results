using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.Name).HasMaxLength(Limits.Name);
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(Limits.Name);
            board.HasOne<AppUser>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        builder.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.Name);
        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.Name);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasMany(c => c.Labels).WithOne().HasForeignKey(l => l.CardId);
            card.HasMany(c => c.Assignees).WithMany();
        });
        builder.Entity<CardLabel>().HasKey(l => new { l.CardId, l.LabelId });
        builder.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistItem);
        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });
    }
}
