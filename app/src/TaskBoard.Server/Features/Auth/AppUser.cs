using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Features.Auth;

/// <summary>A User: a person who can sign in.</summary>
public class AppUser : IdentityUser<Guid>
{
    public required string Name { get; set; }
}
