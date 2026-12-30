using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data;

public class User : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
