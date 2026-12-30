using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Boards;

public sealed class BoardSeeder(AppDbContext database) : ISeeder
{
    /// <summary>The id of <em>Website relaunch</em>, for the seeders that put things on it.</summary>
    public static readonly Guid WebsiteRelaunchId = new("8f4a1c52-0d3e-4b7a-9a61-2c5e7d9b1f30");

    public int Order => 10;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var board = new Board { Id = WebsiteRelaunchId, Name = "Website relaunch" };
        board.Memberships.Add(await MembershipAsync("alice@example.test", BoardRole.Owner, cancellationToken));
        board.Memberships.Add(await MembershipAsync("bob@example.test", BoardRole.Member, cancellationToken));
        database.Boards.Add(board);
    }

    private async Task<Membership> MembershipAsync(string email, BoardRole role, CancellationToken cancellationToken) =>
        new() { User = await database.Users.SingleAsync(user => user.Email == email, cancellationToken), Role = role };
}
