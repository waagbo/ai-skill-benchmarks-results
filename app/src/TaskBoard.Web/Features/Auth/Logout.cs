using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

internal static class Logout
{
    public static async Task<NoContent> HandleAsync(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }
}
