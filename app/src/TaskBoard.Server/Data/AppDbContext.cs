using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Features.Auth;

namespace TaskBoard.Server.Data;

/// <summary>
/// Features keep their entities and <c>IEntityTypeConfiguration</c> classes in their own folder, and add their
/// sets in their own part of this class (<c>public DbSet&lt;Board&gt; Boards => Set&lt;Board&gt;();</c>).
/// </summary>
public partial class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
