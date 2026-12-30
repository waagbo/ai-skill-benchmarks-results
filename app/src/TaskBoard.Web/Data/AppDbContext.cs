using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    /// <summary>
    /// Holds the board row until the current transaction ends, so changes to one board happen one at a time.
    /// Without it, two moves at once could give two cards the same position.
    /// </summary>
    public Task LockBoardAsync(Guid boardId, CancellationToken cancellation) =>
        Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellation);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(100);
            user.HasIndex(u => u.NormalizedEmail).IsUnique();
        });

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.ToTable("ChecklistItems");
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(20);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.ToTable("CardLabels");
            cardLabel.HasKey(c => new { c.CardId, c.LabelId });
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.ToTable("CardAssignees");
            assignee.HasKey(a => new { a.CardId, a.UserId });
        });
    }
}
