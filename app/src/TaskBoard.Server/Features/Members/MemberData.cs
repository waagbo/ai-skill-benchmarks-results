using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;

namespace TaskBoard.Server.Features.Members;

/// <summary>
/// Locks on memberships, for use inside a transaction. Whoever assigns a Member and whoever removes one
/// takes these before locking any Card, so the two wait for each other and cannot deadlock.
/// </summary>
public static class MemberData
{
    /// <summary>Until the transaction ends, none of these memberships can be ended.</summary>
    public static Task HoldMembersAsync(this AppDbContext db, Guid boardId, Guid[] userIds) =>
        db.Set<BoardMember>()
            .FromSql($"""SELECT * FROM "BoardMember" WHERE "BoardId" = {boardId} AND "UserId" = ANY({userIds}) FOR KEY SHARE""")
            .AsNoTracking()
            .ToListAsync();

    /// <summary>The membership, locked for ending it. Null when there is none.</summary>
    public static async Task<BoardMember?> LockMemberAsync(this AppDbContext db, Guid boardId, Guid userId) =>
        (await db.Set<BoardMember>()
            .FromSql($"""SELECT * FROM "BoardMember" WHERE "BoardId" = {boardId} AND "UserId" = {userId} FOR UPDATE""")
            .ToListAsync()).SingleOrDefault();
}
