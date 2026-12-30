using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public static class TypedEmail
{
    /// <summary>The user with an address as someone typed it, or null when there is none.</summary>
    public static async Task<AppUser?> FindByTypedEmailAsync(this UserManager<AppUser> users, string? email) =>
        email is not null && TextRules.CanBeStored(email) ? await users.FindByEmailAsync(email.Trim()) : null;
}
