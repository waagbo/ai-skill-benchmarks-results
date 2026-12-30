using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
