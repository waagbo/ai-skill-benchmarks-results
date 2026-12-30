using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Domain;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Infrastructure;

/// <summary>The name of something that no two on one Board may share, such as a List or a Label.</summary>
/// <param name="kind">What it names, as the refusals call it.</param>
internal sealed class UniqueName(string kind, int maxLength)
{
    public bool TryNormalize(string? input, [NotNullWhen(true)] out string? name, [NotNullWhen(false)] out IResult? refusal)
    {
        refusal = Names.TryNormalize(input, maxLength, out name)
            ? null
            : Refusals.Invalid("name", $"A {kind} needs a name of at most {maxLength} characters.");
        return refusal is null;
    }

    public IResult Taken(string name) => Results.Problem(
        $"This board already has a {kind} called \"{name}\".", statusCode: StatusCodes.Status409Conflict);

    /// <summary>Saves, answering a refusal if someone else took the name in the meantime.</summary>
    public async Task<IResult?> SaveAsync(AppDbContext db, string name)
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return Taken(name);
        }
    }
}
