using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Labels;
using TaskBoard.Rules.Labels;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Labels;

/// <summary>Adding and renaming Labels: Board changes, stored at once. There is no way to delete one.</summary>
public sealed class LabelEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var labels = api.MapBoard().MapGroup("/labels");
        labels.MapPost("", CreateAsync);
        labels.MapPut("/{labelId:guid}", RenameAsync);
    }

    private static async Task<IResult> CreateAsync(Guid boardId, CreateLabelRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        if (!IsValid(name))
        {
            return InvalidName();
        }

        if (!Enum.IsDefined(request.Colour))
        {
            return Results.Problem("Choose one of the label colours.", statusCode: StatusCodes.Status400BadRequest);
        }

        // The Board's lock, so that two requests cannot both find the name free. No Card's version moves.
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var others = await database.Labels.Where(label => label.BoardId == boardId).Select(label => label.Name).ToListAsync(cancellationToken);
        if (LabelName.IsTaken(name, others))
        {
            return Taken(name);
        }

        var label = new Label { BoardId = boardId, Name = name, Colour = request.Colour };
        database.Labels.Add(label);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created((string?)null, new LabelSummary(label.Id, label.Name, label.Colour));
    }

    private static async Task<IResult> RenameAsync(Guid boardId, Guid labelId, RenameLabelRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var labels = await database.Labels.Where(label => label.BoardId == boardId).ToListAsync(cancellationToken);
        var renamed = labels.SingleOrDefault(label => label.Id == labelId);
        if (renamed is null)
        {
            return Results.NotFound();
        }

        var name = request.Name?.Trim() ?? "";
        if (!IsValid(name))
        {
            return InvalidName();
        }

        if (LabelName.IsTaken(name, labels.Where(label => label != renamed).Select(label => label.Name)))
        {
            return Taken(name);
        }

        renamed.Name = name;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static bool IsValid(string name) => name.Length is > 0 and <= LabelSummary.MaxNameLength;

    private static IResult InvalidName() =>
        Results.Problem($"A label needs a name of at most {LabelSummary.MaxNameLength} characters.", statusCode: StatusCodes.Status400BadRequest);

    private static IResult Taken(string name) =>
        Results.Problem($"This board already has a label called \"{name}\".", statusCode: StatusCodes.Status409Conflict);
}
