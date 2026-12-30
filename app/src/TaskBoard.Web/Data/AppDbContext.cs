using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    /// <summary>
    /// Starts a transaction that holds a row lock on the board. Every change that depends on the current
    /// order or content of a board goes through this, so concurrent requests cannot corrupt positions.
    /// </summary>
    public async Task<IDbContextTransaction> LockBoardAsync(Guid boardId, CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellationToken);
        return transaction;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(Limits.DisplayName);

        // Ids are assigned in code. Without this EF would take a new entity with an id for an existing one.
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Id).ValueGeneratedNever();
            board.Property(b => b.Name).HasMaxLength(Limits.BoardName);
        });

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.HasOne(m => m.Board).WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Id).ValueGeneratedNever();
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne<Board>().WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Id).ValueGeneratedNever();
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Id).ValueGeneratedNever();
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Id).ValueGeneratedNever();
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(x => new { x.CardId, x.LabelId });
            cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(x => x.CardId);
            cardLabel.HasOne<Label>().WithMany().HasForeignKey(x => x.LabelId);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(x => new { x.CardId, x.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(x => x.CardId);
            assignee.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId);
        });
    }
}
