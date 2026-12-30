using Microsoft.AspNetCore.Identity;
using TaskBoard.Api.Data;
using TaskBoard.Shared;

namespace TaskBoard.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", async (LoginRequest request, UserManager<User> users, SignInManager<User> signIn) =>
        {
            var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null) return Results.Unauthorized();
            var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            return result.Succeeded ? Results.Ok(ToDto(user)) : Results.Unauthorized();
        }).AllowAnonymous();

        api.MapPost("/auth/logout", async (SignInManager<User> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        api.MapGet("/auth/me", async (HttpContext http, UserManager<User> users) =>
            await users.GetUserAsync(http.User) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static UserDto ToDto(User user) => new(user.Id, user.DisplayName, user.Email!);
}
