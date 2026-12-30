using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public class BoardDbContext(DbContextOptions<BoardDbContext> options)
    : IdentityUserContext<AppUser>(options), IDataProtectionKeyContext
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<AppUser>().Property(u => u.Name).HasMaxLength(Limits.Name);
        model.Entity<AppUser>().HasIndex(u => u.NormalizedEmail).IsUnique();

        model.Entity<Board>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(Limits.Name);
            b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.BoardId);
            b.HasMany(x => x.Labels).WithOne().HasForeignKey(x => x.BoardId);
            b.HasMany(x => x.Lists).WithOne().HasForeignKey(x => x.BoardId);
        });
        model.Entity<BoardMember>().HasKey(m => new { m.BoardId, m.UserId });
        model.Entity<Label>().Property(x => x.Name).HasMaxLength(Limits.Name);
        model.Entity<BoardList>().Property(x => x.Name).HasMaxLength(Limits.Name);
        model.Entity<Card>(c =>
        {
            c.Property(x => x.Title).HasMaxLength(Limits.Title);
            c.Property(x => x.Description).HasMaxLength(Limits.Description);
            c.Property(x => x.Version).IsConcurrencyToken();
            // Archived cards are left out everywhere unless a query asks for them.
            c.HasQueryFilter(x => x.ArchivedAt == null);
            c.HasOne(x => x.List).WithMany(x => x.Cards).HasForeignKey(x => x.ListId);
            c.HasMany(x => x.Labels).WithMany();
            c.HasMany(x => x.Assignees).WithOne().HasForeignKey(x => x.CardId);
            c.HasMany(x => x.Checklist).WithOne().HasForeignKey(x => x.CardId);
        });
        model.Entity<CardAssignee>(a =>
        {
            a.HasKey(x => new { x.CardId, x.UserId });
            a.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId);
        });
        model.Entity<ChecklistItem>(i =>
        {
            i.Property(x => x.Text).HasMaxLength(Limits.ChecklistText);
            // Ids are chosen by us, so EF must not mistake a new item for an existing one.
            i.Property(x => x.Id).ValueGeneratedNever();
        });
    }
}
