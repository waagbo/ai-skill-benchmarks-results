using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskBoard.Api.Data;

/// <summary>Used by `dotnet ef` so migrations do not need a running application or database.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=taskboard;Username=postgres;Password=postgres")
            .Options;

        return new AppDbContext(options);
    }
}
