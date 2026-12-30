using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> Members => Set<BoardMember>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<AppUser>().Property(u => u.Name).HasMaxLength(Limits.Name);

        model.Entity<Board>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(Limits.Name);
            b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        model.Entity<Label>().Property(l => l.Name).HasMaxLength(Limits.LabelName);
        model.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.Name);
        model.Entity<Card>(c =>
        {
            c.Property(x => x.Title).HasMaxLength(Limits.CardTitle);
            c.Property(x => x.Description).HasMaxLength(Limits.Description);
        });
        model.Entity<CardLabel>().HasKey(x => new { x.CardId, x.LabelId });
        model.Entity<CardAssignee>().HasKey(x => new { x.CardId, x.UserId });
        model.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
    }
}
