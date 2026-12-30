using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

internal sealed class BoardDbContext(DbContextOptions<BoardDbContext> options)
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

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);

        // Boards, lists and cards are never deleted, so nothing may cascade to or from them.
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(TextLimits.BoardName);
            board.HasOne<AppUser>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
            board.HasMany(b => b.Members).WithOne().HasForeignKey(m => m.BoardId).OnDelete(DeleteBehavior.Restrict);
            board.HasMany(b => b.Lists).WithOne().HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Restrict);
            board.HasMany(b => b.Labels).WithOne().HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BoardList>().Property(l => l.Name).HasMaxLength(TextLimits.ListName);

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(TextLimits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(TextLimits.Description);
            card.Property(c => c.Version).IsConcurrencyToken();
            card.HasOne(c => c.List).WithMany().HasForeignKey(c => c.ListId).OnDelete(DeleteBehavior.Restrict);
            card.HasOne<Board>().WithMany().HasForeignKey(c => c.BoardId).OnDelete(DeleteBehavior.Restrict);
            card.HasIndex(c => new { c.ListId, c.Position });
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(TextLimits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(TextLimits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(16);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });

        builder.Entity<CardLabel>(link =>
        {
            link.ToTable("CardLabels");
            link.HasKey(l => new { l.CardId, l.LabelId });
            link.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(l => l.CardId);
            link.HasOne(l => l.Label).WithMany().HasForeignKey(l => l.LabelId);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.ToTable("CardAssignees");
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
            assignee.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.ToTable("ChecklistItems");
            item.Property(i => i.Text).HasMaxLength(TextLimits.ChecklistItem);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });
    }
}
