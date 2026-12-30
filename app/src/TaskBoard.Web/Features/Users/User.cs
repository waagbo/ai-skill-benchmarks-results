using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Web.Features.Users;

/// <summary>A person who can sign in. The email doubles as the Identity user name.</summary>
public sealed class User : IdentityUser<Guid>
{
    public required string Name { get; set; }
}
