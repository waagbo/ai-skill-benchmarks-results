using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TaskBoard.Server.Data;

public static class DatabaseErrors
{
    /// <summary>Whether the write was refused because another request has stored the same key or name meanwhile.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
