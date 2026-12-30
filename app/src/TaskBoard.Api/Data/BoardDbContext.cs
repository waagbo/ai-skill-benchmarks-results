using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

public class BoardDbContext(DbContextOptions<BoardDbContext> options) : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>().Property(u => u.DisplayName).HasMaxLength(Limits.Name);
        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.Name);
        builder.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        builder.Entity<BoardList>().ToTable("Lists").Property(l => l.Name).HasMaxLength(Limits.Name);
        builder.Entity<Label>().Property(l => l.Name).HasMaxLength(Limits.LabelName);
        builder.Entity<Label>().Property(l => l.Colour).HasConversion<string>();
        builder.Entity<BoardMember>().Property(m => m.Role).HasConversion<string>();
        builder.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistText);

        var card = builder.Entity<Card>();
        card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
        card.Property(c => c.Description).HasMaxLength(Limits.Description);
        card.HasMany(c => c.Labels).WithMany().UsingEntity("CardLabels");
        card.HasMany(c => c.Assignees).WithMany().UsingEntity("CardAssignees");
    }
}
