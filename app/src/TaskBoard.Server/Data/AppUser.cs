using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    public UserDto ToDto() => new(Id, Email!, DisplayName);
}

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> user) => user.Property(u => u.DisplayName).HasMaxLength(200);
}
