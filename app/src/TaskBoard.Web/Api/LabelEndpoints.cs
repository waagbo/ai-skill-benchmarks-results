using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class LabelEndpoints
{
    private static string NameRule => $"A label name has 1 to {Limits.LabelName} characters.";

    public static void MapLabels(this IEndpointRouteBuilder api)
    {
        var labels = api.MapGroup("/boards/{boardId:guid}/labels");

        labels.MapPost("/", (Guid boardId, CreateLabelRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                if (Text.Name(request.Name, Limits.LabelName) is not { } name || request.Id == Guid.Empty)
                {
                    return Refusals.Invalid(NameRule);
                }

                if (!Enum.IsDefined(request.Color))
                {
                    return Refusals.Invalid("A label has one of the five colours.");
                }

                if (await db.Labels.FindAsync([request.Id], cancel) is { } existing)
                {
                    return existing.BoardId == board.Id ? null : Refusals.Invalid("That id is taken.");
                }

                var normalized = name.ToUpperInvariant();
                if (await db.Labels.AnyAsync(l => l.BoardId == board.Id && l.NormalizedName == normalized, cancel))
                {
                    return Taken(name);
                }

                db.Labels.Add(new Label { Id = request.Id, BoardId = board.Id, Name = name, NormalizedName = normalized, Color = request.Color });
                return null;
            }, cancel));

        labels.MapPut("/{labelId:guid}/name", (Guid boardId, Guid labelId, RenameRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == board.Id, cancel);
                if (label is null)
                {
                    return Refusals.NotOnBoard();
                }

                if (Text.Name(request.Name, Limits.LabelName) is not { } name)
                {
                    return Refusals.Invalid(NameRule);
                }

                if (label.Name != name && label.Name != request.ExpectedName)
                {
                    return Refusals.Conflict("name_changed", "Someone else has renamed this label.");
                }

                var normalized = name.ToUpperInvariant();
                if (await db.Labels.AnyAsync(l => l.BoardId == board.Id && l.Id != label.Id && l.NormalizedName == normalized, cancel))
                {
                    return Taken(name);
                }

                label.Name = name;
                label.NormalizedName = normalized;
                return null;
            }, cancel));
    }

    private static IResult Taken(string name) => Refusals.Conflict("label_exists", $"This board already has a label named {name}.");
}
