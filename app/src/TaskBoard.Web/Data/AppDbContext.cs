using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Domain;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(Limits.UserName);

        model.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        model.Entity<Membership>(membership =>
        {
            membership.HasKey(m => new { m.BoardId, m.UserId });
            // At most one Owner per Board.
            membership.HasIndex(m => m.BoardId).IsUnique().HasFilter($"\"Role\" = {(int)BoardRole.Owner}");
        });

        model.Entity<BoardList>(list =>
        {
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasIndex(l => new { l.BoardId, l.Name }).IsUnique().HasFilter("NOT \"IsRemoved\"");
        });

        model.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.CardDescription);
            card.Property(c => c.Version).IsConcurrencyToken();
            card.HasMany(c => c.Labels).WithMany(l => l.Cards).UsingEntity(join => join.ToTable("CardLabels"));
            card.HasMany(c => c.Assignees).WithMany().UsingEntity(join => join.ToTable("CardAssignees"));
        });

        model.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistItemText);

        model.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        });
    }
}
