using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", LoginAsync).AllowAnonymous();
        api.MapPost("/auth/logout", LogoutAsync);
        api.MapGet("/auth/me", MeAsync);
    }

    private static async Task<Results<Ok<UserDto>, JsonHttpResult<ApiError>>> LoginAsync(
        LoginRequest request, UserManager<User> users, SignInManager<User> signIn)
    {
        var user = await users.FindByEmailAsync(request.Email ?? "");
        if (user is null || !await users.CheckPasswordAsync(user, request.Password ?? ""))
        {
            // One answer for both, so the response does not reveal which emails exist.
            return TypedResults.Json(new ApiError("Wrong email or password."), statusCode: StatusCodes.Status401Unauthorized);
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return TypedResults.Ok(user.ToDto());
    }

    private static async Task<NoContent> LogoutAsync(SignInManager<User> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<UserDto>, UnauthorizedHttpResult>> MeAsync(
        ClaimsPrincipal principal, UserManager<User> users)
    {
        var user = await users.GetUserAsync(principal);
        return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(user.ToDto());
    }

    private static UserDto ToDto(this User user) => new(user.Id, user.DisplayName, user.Email!);
}
