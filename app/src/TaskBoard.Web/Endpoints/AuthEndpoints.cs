using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class AuthEndpoints
{
    // One sign-in attempt per account at a time. Identity updates its failure counter optimistically:
    // simultaneous attempts would lose counts, and could reject a correct password.
    private static readonly SemaphoreSlim[] SignInGates =
        Enumerable.Range(0, 32).Select(_ => new SemaphoreSlim(1)).ToArray();

    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (
            LoginRequest request, UserManager<AppUser> users, SignInManager<AppUser> signIn, CancellationToken cancellation) =>
        {
            var email = request.Email?.Trim() ?? "";
            var gate = SignInGates[(uint)StringComparer.OrdinalIgnoreCase.GetHashCode(email) % SignInGates.Length];
            await gate.WaitAsync(cancellation);
            try
            {
                var user = await users.FindByEmailAsync(email);
                if (user is null)
                {
                    // Spend about as long as for a wrong password, so timing does not reveal accounts.
                    users.PasswordHasher.HashPassword(new AppUser(), request.Password ?? "");
                    return Results.Unauthorized();
                }

                var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
                return result.Succeeded ? Results.Ok(ToDto(user))
                    : result.IsLockedOut ? Results.StatusCode(StatusCodes.Status429TooManyRequests)
                    : Results.Unauthorized();
            }
            finally
            {
                gate.Release();
            }
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return TypedResults.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(ToDto(user))
                : Results.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
