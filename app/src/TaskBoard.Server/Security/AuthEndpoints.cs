using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Security;

public static class AuthEndpoints
{
    // Checked when the email is unknown, so that answer takes as long as the one for a wrong password.
    private static readonly string UnknownUserHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(SecuritySetup.LoginRateLimit);

        auth.MapPost("/logout", async (HttpContext http, SignInManager<AppUser> signIn, AppDbContext db) =>
        {
            await Sessions.EndAsync(http, db, IdentityConstants.ApplicationScheme);
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        auth.MapGet("/me", async (HttpContext context, UserManager<AppUser> users) =>
            await users.GetUserAsync(context.User) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        IPasswordHasher<AppUser> hasher)
    {
        // PostgreSQL refuses a null character, so such an email address is no one's.
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password)
            || request.Email.Length > Limits.Email || request.Password.Length > Limits.Password
            || request.Email.Contains('\0'))
        {
            return Results.Unauthorized();
        }

        var user = await users.FindByEmailAsync(request.Email.Trim());
        // A locked account takes the same path as an unknown one, so the time to answer does not tell them apart.
        if (user is null || await users.IsLockedOutAsync(user))
        {
            hasher.VerifyHashedPassword(new AppUser(), UnknownUserHash, request.Password);
            return Results.Unauthorized();
        }

        // One answer for a wrong password and a locked account, so neither shows which accounts exist.
        var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? Results.Ok(ToDto(user)) : Results.Unauthorized();
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
