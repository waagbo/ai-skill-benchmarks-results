using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Features.Auth;

/// <summary>A User. The user name is the email address.</summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public required string Name { get; set; }
}
