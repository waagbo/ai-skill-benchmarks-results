using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Labels;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Labels;

public sealed class LabelsFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.Labels, CreateAsync);
        app.MapPut(ApiRoutes.OneLabel, RenameAsync);
    }

    private static Task<IResult> CreateAsync(
        Guid boardId, CreateLabelRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        // One at a time per board, like changes of order, so that no other label takes the name after the check.
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            if (!NameRules.IsValid(request.Name) || request.Color is not { } color || !Enum.IsDefined(color))
            {
                return Results.BadRequest();
            }

            var label = new Label { BoardId = boardId, Name = request.Name.Trim(), Color = color };
            if (await IsNameTakenAsync(db, label, cancel))
            {
                return Results.Conflict();
            }

            db.Labels.Add(label);
            await db.SaveChangesAsync(cancel);
            return Results.Created(ApiRoutes.LabelById(boardId, label.Id), null);
        }, cancel);

    // The cards with the label keep their version: a rename does not change which labels they have.
    private static Task<IResult> RenameAsync(
        Guid boardId, Guid labelId, RenameLabelRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId, cancel);
            if (label is null)
            {
                return Results.NotFound();
            }

            if (!NameRules.IsValid(request.Name))
            {
                return Results.BadRequest();
            }

            label.Name = request.Name.Trim();
            if (await IsNameTakenAsync(db, label, cancel))
            {
                return Results.Conflict();
            }

            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);

    /// <summary>Whether another label of the board has this name, ignoring case.</summary>
    private static Task<bool> IsNameTakenAsync(AppDbContext db, Label label, CancellationToken cancel) =>
        db.Labels.AnyAsync(
            other => other.BoardId == label.BoardId && other.Id != label.Id && other.NormalizedName == label.NormalizedName,
            cancel);
}
