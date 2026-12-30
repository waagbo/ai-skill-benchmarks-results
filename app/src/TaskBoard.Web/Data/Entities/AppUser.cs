using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Web.Data.Entities;

public sealed class AppUser : IdentityUser
{
    public required string DisplayName { get; set; }
}
