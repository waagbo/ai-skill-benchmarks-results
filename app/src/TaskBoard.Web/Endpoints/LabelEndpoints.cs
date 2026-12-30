using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class LabelEndpoints
{
    public static void MapLabels(this RouteGroupBuilder board)
    {
        board.MapPost("/labels", async (
            Guid boardId, CreateLabelRequest request, AppDbContext db, CancellationToken ct) =>
        {
            if (!Api.TryText(request.Name, Limits.LabelName, out var name))
            {
                return Api.TextRequired("A label name", Limits.LabelName);
            }

            if (!Enum.IsDefined(request.Color))
            {
                return Api.Invalid("Choose one of the label colours.");
            }

            await using var transaction = await db.LockBoardAsync(boardId, ct);
            if (await NameTakenAsync(db, boardId, name, exceptId: null, ct))
            {
                return Api.Conflict($"This board already has a label called {name}.");
            }

            var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
            db.Labels.Add(label);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.Created((string?)null, new CreatedDto(label.Id));
        });

        board.MapPut("/labels/{labelId:guid}", async (
            Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext db, CancellationToken ct) =>
        {
            if (!Api.TryText(request.Name, Limits.LabelName, out var name))
            {
                return Api.TextRequired("A label name", Limits.LabelName);
            }

            await using var transaction = await db.LockBoardAsync(boardId, ct);
            var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId, ct);
            if (label is null)
            {
                return Results.NotFound();
            }

            if (await NameTakenAsync(db, boardId, name, exceptId: labelId, ct))
            {
                return Api.Conflict($"This board already has a label called {name}.");
            }

            label.Name = name;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.NoContent();
        });
    }

    // Two labels that differ only in case would look like the same label.
    private static Task<bool> NameTakenAsync(
        AppDbContext db, Guid boardId, string name, Guid? exceptId, CancellationToken ct) =>
#pragma warning disable CA1862 // Translated to SQL, where StringComparison is not available.
        db.Labels.AnyAsync(
            l => l.BoardId == boardId && l.Id != exceptId && l.Name.ToLower() == name.ToLower(), ct);
#pragma warning restore CA1862
}
