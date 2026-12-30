using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskBoard.Web.Data;

/// <summary>Lets <c>dotnet ef migrations add</c> run without a database server.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BoardDbContext>
{
    public BoardDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<BoardDbContext>().UseNpgsql("Host=localhost;Database=taskboard").Options);
}
