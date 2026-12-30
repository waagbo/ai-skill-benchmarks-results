using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();

    /// <summary>
    /// Holds a row lock on the board until the transaction ends, so that two writes to one
    /// board run one after the other. Without it, concurrent moves can corrupt the positions.
    /// </summary>
    public Task LockBoardAsync(Guid boardId, CancellationToken cancellationToken = default) =>
        Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellationToken);

    /// <summary>
    /// Holds a row lock on the account until the transaction ends, so that sign-in attempts for
    /// one account run one after the other. "No key update" lets the account still be referenced
    /// meanwhile, for example by a new membership.
    /// </summary>
    public Task LockAccountAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "AspNetUsers" WHERE "NormalizedEmail" = {normalizedEmail} FOR NO KEY UPDATE""",
            cancellationToken);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);
        builder.Entity<AppUser>().HasIndex(u => u.NormalizedEmail).IsUnique();

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(16);
            member.HasOne(m => m.Board).WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne(l => l.Board).WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(16);
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.ToTable("CardLabels");
            cardLabel.HasKey(c => new { c.CardId, c.LabelId });
            cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(c => c.CardId);
            cardLabel.HasOne<Label>().WithMany().HasForeignKey(c => c.LabelId);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.ToTable("CardAssignees");
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
            assignee.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });
    }
}
