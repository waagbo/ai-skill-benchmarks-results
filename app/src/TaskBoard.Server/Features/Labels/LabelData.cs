using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Labels;

namespace TaskBoard.Server.Features.Labels;

public static class LabelData
{
    /// <summary>Adds the Labels every new Board has, without saving.</summary>
    public static void AddDefaultLabels(this AppDbContext db, Guid boardId)
    {
        Add("Content", LabelColor.Purple);
        Add("Design", LabelColor.Yellow);
        Add("Development", LabelColor.Blue);
        Add("Marketing", LabelColor.Pink);
        Add("Research", LabelColor.Teal);

        void Add(string name, LabelColor color) =>
            db.Add(new Label { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Color = color });
    }

    public static async Task<IReadOnlyList<LabelInfo>> LabelsOfAsync(this AppDbContext db, Guid boardId) =>
        await db.Set<Label>()
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Name)
            .Select(l => new LabelInfo(l.Id, l.Name, l.Color))
            .ToListAsync();
}
