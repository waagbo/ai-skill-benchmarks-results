using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data;

public class AppUser : IdentityUser<Guid>
{
    public string Name { get; set; } = "";
}
