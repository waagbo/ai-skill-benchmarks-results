using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.Lists;

public sealed class ListsSeed(AppDbContext database) : ISeedStep
{
    public int Order => 300;

    public async Task SeedAsync()
    {
        var boardId = await database.Boards.Where(board => board.Name == SeededBoard.Name)
            .Select(board => board.Id).SingleAsync();
        string[] names = ["Backlog", "In progress", "Review", "Done"];
        database.Lists.AddRange(names.Select((name, position) =>
            new BoardList { BoardId = boardId, Name = name, Position = position }));
        await database.SaveChangesAsync();
    }
}
