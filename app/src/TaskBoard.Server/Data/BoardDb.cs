using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

public class BoardDb(DbContextOptions<BoardDb> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> Members => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<AppUser>().Property(u => u.Name).HasMaxLength(Shared.Limits.Name);
        model.Entity<Board>().Property(b => b.Name).HasMaxLength(Shared.Limits.Name);
        model.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Shared.Limits.Name);
        model.Entity<Label>().Property(l => l.Name).HasMaxLength(Shared.Limits.LabelName);
        model.Entity<Card>().Property(c => c.Title).HasMaxLength(Shared.Limits.Title);
        model.Entity<Card>().Property(c => c.Description).HasMaxLength(Shared.Limits.Description);
        model.Entity<ChecklistItem>().Property(c => c.Text).HasMaxLength(Shared.Limits.ChecklistItem);

        model.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        model.Entity<CardLabel>(e =>
        {
            e.HasKey(x => new { x.CardId, x.LabelId });
            e.HasOne<Label>().WithMany().HasForeignKey(x => x.LabelId);
        });
        model.Entity<CardAssignee>(e =>
        {
            e.HasKey(x => new { x.CardId, x.UserId });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId);
        });
        model.Entity<BoardList>().ToTable("Lists");
    }
}
