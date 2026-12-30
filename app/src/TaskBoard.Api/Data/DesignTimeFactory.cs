using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskBoard.Api.Data;

/// <summary>Lets "dotnet ef migrations" work without Aspire. The connection is never opened when adding one.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<BoardDbContext>
{
    public BoardDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<BoardDbContext>().UseNpgsql("Host=localhost;Database=taskboard").Options);
}
