using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TaskBoard.Web.Infrastructure;

public static class Refusals
{
    /// <summary>A 400 naming the field that is wrong and why.</summary>
    public static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Whether a write failed because someone else had just written the same key.</summary>
    public static bool IsUniqueViolation(this DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
