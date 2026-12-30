using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

public sealed class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>
    /// Set when the Owner deletes the Board. It and everything on it stay stored (ADR-0001), but nobody sees them.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<Membership> Members { get; } = [];

    public List<Label> Labels { get; } = [];
}

internal sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> board) =>
        board.Property(b => b.Name).HasMaxLength(CreateBoardRequest.NameMaxLength);
}

public sealed partial class AppDbContext
{
    public DbSet<Board> Boards => Set<Board>();

    /// <summary>The Boards the User can see: those they are a Member of, less the Deleted ones.</summary>
    public IQueryable<Board> BoardsOf(Guid userId) =>
        Boards.Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));

    /// <summary>
    /// Starts a transaction that holds the Board's row until it is committed or disposed. Whatever changes a Card, or
    /// the place of a List or a Card, starts with this, before reading anything. Such changes to one Board are then
    /// made one at a time, each from what the one before has written.
    /// </summary>
    public async Task<IDbContextTransaction> LockBoardAsync(Guid boardId)
    {
        var transaction = await Database.BeginTransactionAsync();
        // Not FOR UPDATE, which would also hold back whatever only points at the Board, such as a new Label.
        await Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR NO KEY UPDATE""");
        return transaction;
    }
}
