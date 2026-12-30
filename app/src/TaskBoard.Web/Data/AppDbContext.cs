using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<Board> Boards => Set<Board>();

    public DbSet<BoardMember> Members => Set<BoardMember>();

    public DbSet<BoardList> Lists => Set<BoardList>();

    public DbSet<Card> Cards => Set<Card>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

    public DbSet<CardLabel> CardLabels => Set<CardLabel>();

    public DbSet<CardAssignee> Assignees => Set<CardAssignee>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<AppUser>().Property(u => u.Name).HasMaxLength(100);
        builder.Entity<Session>().HasOne<AppUser>().WithMany().HasForeignKey(s => s.UserId);
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(Limits.BoardName);
            board.HasOne<AppUser>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.HasOne<Board>().WithMany().HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });
        builder.Entity<BoardList>(list =>
        {
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne<Board>().WithMany().HasForeignKey(l => l.BoardId);
            // Cards refer to a list together with its board, so a card cannot sit in a list of another board.
            list.HasAlternateKey(l => new { l.Id, l.BoardId });
        });
        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne<BoardList>().WithMany().HasForeignKey(c => new { c.ListId, c.BoardId }).HasPrincipalKey(l => new { l.Id, l.BoardId });
        });
        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
            label.HasOne<Board>().WithMany().HasForeignKey(l => l.BoardId);
        });
        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Text).HasMaxLength(Limits.ItemText);
            item.HasOne<Card>().WithMany().HasForeignKey(i => i.CardId);
        });
        builder.Entity<CardLabel>(link =>
        {
            link.HasKey(l => new { l.CardId, l.LabelId });
            link.HasOne<Card>().WithMany().HasForeignKey(l => l.CardId);
            link.HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId);
        });
        builder.Entity<CardAssignee>(link =>
        {
            link.HasKey(a => new { a.CardId, a.UserId });
            link.HasOne<Card>().WithMany().HasForeignKey(a => a.CardId);
            link.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });
    }
}
