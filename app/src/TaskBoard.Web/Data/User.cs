using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Web.Data;

public sealed class User : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
