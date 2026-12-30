using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>().Property(u => u.DisplayName).HasMaxLength(100);

        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(Limits.BoardName);
            board.HasOne<User>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasMany(c => c.Labels).WithMany().UsingEntity("CardLabels");
            card.HasMany(c => c.Assignees).WithMany().UsingEntity("CardAssignees");
        });

        builder.Entity<Label>().Property(l => l.Name).HasMaxLength(Limits.LabelName);

        builder.Entity<ChecklistItem>(item =>
        {
            item.ToTable("ChecklistItems");
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
        });
    }
}
