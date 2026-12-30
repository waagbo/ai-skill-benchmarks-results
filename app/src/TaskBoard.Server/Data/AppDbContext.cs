using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

/// <summary>
/// Do not add entities here. Each entity file declares its own <c>DbSet</c> in a partial of this class and its
/// own <see cref="IEntityTypeConfiguration{TEntity}"/>, which is picked up automatically.
/// </summary>
public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
