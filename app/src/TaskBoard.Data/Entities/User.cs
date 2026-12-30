using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Data.Entities;

/// <summary>A person who can sign in. The email address is also the user name.</summary>
public class User : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
