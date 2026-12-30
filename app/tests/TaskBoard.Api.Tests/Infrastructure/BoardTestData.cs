using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Users and Boards for tests.</summary>
public static class BoardTestData
{
    public static async Task<(UserDto User, HttpClient Browser)> SignInNewUserAsync(
        this TaskBoardApp app, string name = "Test User")
    {
        var user = await app.CreateUserAsync(name);
        return (user, await app.SignInAsync(user.Email));
    }

    /// <summary>A new Board, owned by the User signed in on this browser.</summary>
    public static async Task<BoardSummaryDto> CreateBoardAsync(this HttpClient browser, string name = "Test board")
    {
        var response = await browser.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummaryDto>())!;
    }

    /// <summary>
    /// Whether no two Lists of the Board, and no two Cards of one of its Lists, have the same position. The API gives
    /// the order only, in which a tie does not show until a later change, so this reads the database.
    /// </summary>
    public static async Task AssertPositionsDifferAsync(this TaskBoardApp app, Guid boardId)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var lists = await db.ListsOf(boardId).Select(l => l.Position).ToListAsync();
        Assert.Equal(lists.Distinct(), lists);
        var cards = await db.CardsOf(boardId).Select(c => new { c.ListId, c.Position }).ToListAsync();
        Assert.Equal(cards.Distinct().Count(), cards.Count);
    }

    /// <summary>
    /// Makes the User a Member, an Editor unless said otherwise. Writes to the database, without going through the API.
    /// </summary>
    public static async Task AddMemberAsync(
        this TaskBoardApp app, Guid boardId, UserDto user, BoardRole role = BoardRole.Editor)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new Membership { BoardId = boardId, UserId = user.Id, Role = role });
        await db.SaveChangesAsync();
    }
}
