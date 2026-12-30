using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskBoard.Data;

/// <summary>Lets <c>dotnet ef</c> build the model without the server. Adding a migration needs no database.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskBoardDbContext>
{
    public TaskBoardDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TaskBoardDbContext>().UseNpgsql().Options);
}
