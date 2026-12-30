using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class LabelEndpoints
{
    public static void MapLabelEndpoints(this RouteGroupBuilder api)
    {
        var labels = api.MapGroup("/boards/{boardId:guid}/labels");
        labels.MapPost("/", AddAsync);
        labels.MapPut("/{labelId:guid}", RenameAsync);
    }

    private static Task<IResult> AddAsync(
        Guid boardId,
        CreateLabelRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            if (TextRules.CheckLabelName(request.Name) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            if (!Enum.IsDefined(request.Color))
            {
                return Problems.Invalid("This is not one of the label colours.");
            }

            var name = request.Name.Trim();
            var normalized = name.ToUpperInvariant();
            if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.NormalizedName == normalized, cancellation))
            {
                return NameTaken();
            }

            var label = new Label
            {
                Id = Guid.CreateVersion7(),
                BoardId = boardId,
                Name = name,
                NormalizedName = normalized,
                Color = request.Color,
            };
            db.Labels.Add(label);
            return Results.Created((string?)null, new CreatedDto(label.Id));
        }, cancellation);

    private static Task<IResult> RenameAsync(
        Guid boardId,
        Guid labelId,
        RenameLabelRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            var label = await db.Labels.SingleOrDefaultAsync(
                l => l.Id == labelId && l.BoardId == boardId, cancellation);
            if (label is null)
            {
                return Refusals.NotFound("This label does not exist.");
            }

            if (TextRules.CheckLabelName(request.Name) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            var name = request.Name.Trim();
            var normalized = name.ToUpperInvariant();
            if (await db.Labels.AnyAsync(
                l => l.BoardId == boardId && l.Id != labelId && l.NormalizedName == normalized, cancellation))
            {
                return NameTaken();
            }

            (label.Name, label.NormalizedName) = (name, normalized);
            return Results.NoContent();
        }, cancellation);

    private static IResult NameTaken() =>
        Refusals.Conflict(ErrorCodes.LabelExists, "This board already has a label with this name.");
}
