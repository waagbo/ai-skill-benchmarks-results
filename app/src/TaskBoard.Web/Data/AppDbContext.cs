using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Web.Data;

/// <summary>
/// Partial, so that each feature declares its own sets next to its entities. Entity configuration
/// is picked up from every <see cref="IEntityTypeConfiguration{TEntity}"/> in the assembly.
/// </summary>
public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<User, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
