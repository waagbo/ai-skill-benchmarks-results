using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

/// <summary>Something whose name no other of its kind on the same Board may have: a List or a Label.</summary>
public interface IUniquelyNamed
{
    Guid Id { get; }

    string Name { get; set; }
}

public static class UniqueNames
{
    /// <summary>The refusal if one of <paramref name="others"/> has the name, or null.</summary>
    public static IResult? Refusal(string name, IEnumerable<IUniquelyNamed> others, string kind) =>
        Names.IsTaken(name, others.Select(other => other.Name))
            ? Problems.Conflict($"This Board already has a {kind} with that name.")
            : null;

    /// <summary>The whole request to rename one of a Board's Lists or Labels.</summary>
    /// <param name="ofBoard">All that the Board has of this kind, against which the name is checked.</param>
    public static async Task<IResult> RenameAsync<T>(
        this AppDbContext database, BoardAccess access, IQueryable<T> ofBoard, Guid id, string name, string kind,
        CancellationToken cancellationToken)
        where T : class, IUniquelyNamed
    {
        if (Names.Problem(name) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        var refusal = await database.ChangeBoardAsync(access, async () =>
        {
            var all = await ofBoard.ToListAsync(cancellationToken);
            if (all.SingleOrDefault(item => item.Id == id) is not { } renamed)
            {
                return Problems.NotFound();
            }

            if (Refusal(name, all.Where(item => item != renamed), kind) is { } taken)
            {
                return taken;
            }

            renamed.Name = name.Trim();
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }
}
