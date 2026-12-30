using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Labels;

public sealed class LabelsFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ISeedStep, LabelsSeed>();
        services.AddScoped<IBoardViewPart, LabelsBoardViewPart>();
        services.AddScoped<ICardPart, LabelsCardPart>();
    }

    public void MapEndpoints(RouteGroupBuilder api)
    {
        var labels = api.MapBoardGroup().MapGroup("/labels");
        labels.MapPost("/", AddAsync);
        labels.MapPut("/{labelId:guid}", RenameAsync);
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddLabelRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken)
    {
        if (Names.Problem(request.Name) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        if (!Enum.IsDefined(request.Colour))
        {
            return Problems.Invalid("A Label takes one of the five colours.");
        }

        Label label = null!;
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var labels = await database.Labels.OfBoard(boardId).ToListAsync(cancellationToken);
            if (UniqueNames.Refusal(request.Name, labels, "Label") is { } taken)
            {
                return taken;
            }

            label = new Label { BoardId = boardId, Name = request.Name.Trim(), Colour = request.Colour };
            database.Labels.Add(label);
            return null;
        }, cancellationToken);

        return refusal ?? Results.Created((string?)null, new LabelView(label.Id, label.Name, label.Colour));
    }

    private static Task<IResult> RenameAsync(
        Guid boardId, Guid labelId, RenameLabelRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken) =>
        database.RenameAsync(
            context.BoardAccess(), database.Labels.OfBoard(boardId), labelId, request.Name, "Label", cancellationToken);}
